using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.LodOverrides.Buffers;
using ZZMI_Hub.Tools.LodOverrides.Copies;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.LodOverrides.Levels;

internal sealed class Bindings(ModContext mod, string step, BlendOwners blendOwners)
{
	private readonly record struct Spot(LodRotation Rotation, LodOffset? Offset);

	private readonly record struct Needs(
		OverrideMatch Match,
		int Level,
		Spot? Spot,
		IReadOnlyDictionary<int, IReadOnlyList<BoneLink>>? Remap,
		string? RemapKey,
		VertexLayout? Texcoord = null,
		bool KeepsBlends = false)
	{
		public (Spot? Spot, string? Remap, string? Texcoord, bool KeepsBlends) Shape => (Spot, RemapKey, Texcoord?.Describe(), KeepsBlends);

		public (string Owner, int Level, BufferRole Role) Key(BufferRole role) => (Match.Component.Owner, Level, role);
	}

	private readonly Dictionary<(string List, int Level, (Spot? Spot, string? Remap, string? Texcoord, bool KeepsBlends) Shape), string?> _lists = new();
	private readonly Dictionary<(string Resource, int Level, Spot Spot), string?> _positions = new();
	private readonly Dictionary<(string Resource, int Level, string Remap), string?> _blends = new();
	private readonly Dictionary<(string Resource, string Layout), string?> _texcoords = new();
	private readonly List<(string Owner, int Level, BufferRole Role)> _needed = [];
	private readonly HashSet<(string Owner, int Level, BufferRole Role)> _bound = [];
	private readonly HashSet<(string Owner, int Level, BufferRole Role)> _reported = [];

	public string? ListFor(OverrideMatch match, ComponentSnapshot lod, int level, string? commands)
	{
		var offset = lod.Offset is { IsNone: false } moved ? moved : null;
		Spot? spot = LodRotation.IsNoneOrNull(lod.Rotation) && offset is null ? null : new Spot(lod.Rotation ?? new LodRotation(), offset);
		var remap = RemapOf(lod);
		if (commands is null)
			return null;

		var texcoord = TexcoordOf(match, lod, level);
		var needs = new Needs(match, level, spot, remap, BlendRemapCopy.KeyOf(remap), texcoord);
		if (spot is not null)
			Need(needs.Key(BufferRole.Position));
		if (remap is not null)
			Need(needs.Key(BufferRole.Blend));

		if (needs.Shape != default && mod.ResolveSection(commands) is null)
		{
			var subject = new ReportSubject(match.Component.Owner);
			mod.Report.Warning(step, subject, MessageCode.LodCommandsNotFound, match.Component.Owner, level, commands);
		}

		return ListOf(needs, commands) ?? commands;
	}

	public void SkipMerged(OverrideMatch match, ComponentSnapshot lod, int level)
	{
		if (RemapOf(lod) is not null && _reported.Add((match.Component.Owner, level, BufferRole.Blend)))
			Warn(match.Component.Owner, level, BufferRole.Blend);
	}

	public void BindMerged(OverrideMatch match, ComponentSnapshot lod, int level, IniSection copy)
	{
		if (TexcoordOf(match, lod, level) is not { } texcoord)
			return;

		var needs = new Needs(match, level, null, null, null, texcoord, KeepsBlends: true);
		foreach (var line in copy.Walk().ToList())
			Rebind(needs, line.Entry);
	}

	public void WarnUnbound()
	{
		foreach (var key in _needed.Where(key => !_bound.Contains(key) && !_reported.Contains(key)))
			Warn(key.Owner, key.Level, key.Role);
	}

	private static IReadOnlyDictionary<int, IReadOnlyList<BoneLink>>? RemapOf(ComponentSnapshot lod) =>
		lod.BoneRemap is { Count: > 0 } remap ? remap : null;

	private VertexLayout? TexcoordOf(OverrideMatch match, ComponentSnapshot lod, int level)
	{
		var source = match.Component.Source;
		if (string.IsNullOrEmpty(lod.Texcoord) || lod.Texcoord.Equals(source?.Texcoord, StringComparison.OrdinalIgnoreCase))
			return null;

		if (lod.Layouts?.Get(BufferRole.Texcoord) is not { Elements.Count: > 0 } layout)
		{
			if (_reported.Add((match.Component.Owner, level, BufferRole.Texcoord)))
				Warn(match.Component.Owner, level, BufferRole.Texcoord);

			return null;
		}

		return source?.Layouts is { } known && known.Get(BufferRole.Texcoord).Describe() == layout.Describe() ? null : layout;
	}

	private void Need((string Owner, int Level, BufferRole Role) key)
	{
		if (!_needed.Contains(key))
			_needed.Add(key);
	}

	private void Warn(string owner, int level, BufferRole role) =>
		mod.Report.Warning(step, new ReportSubject(owner), NotApplied(role), owner, level);

	private static MessageCode NotApplied(BufferRole role) => role switch
	{
		BufferRole.Blend => MessageCode.LodBoneRemapNotApplied,
		BufferRole.Texcoord => MessageCode.LodTexcoordNotApplied,
		_ => MessageCode.LodRotationNotApplied,
	};

	private string? ListOf(Needs needs, string name)
	{
		var key = (name, needs.Level, needs.Shape);
		if (!_lists.ContainsKey(key))
			DepthFirst.Run(name, inner => Clone(needs, inner));

		return _lists[key];
	}

	private IEnumerable<string> Clone(Needs needs, string name)
	{
		var key = (name, needs.Level, needs.Shape);
		if (!_lists.TryAdd(key, null) || mod.ResolveSection(name) is not var (list, document))
			yield break;

		var clone = new IniSection(SectionNames.Unique(NamespaceInis(), $"{list.Name}LoD{needs.Level}", "_"));
		clone.Body.AddRange(list.Body.Select(node => node.Clone()));

		var changed = false;
		foreach (var line in clone.Walk().ToList())
		{
			if (line.Entry.Is("run"))
				yield return line.Entry.ValueCode;

			changed |= Rebind(needs, line.Entry);
		}

		if (!changed)
			yield break;

		document.InsertAfter(list, clone);
		mod.OwnerOf(list).IniEdited(step, ReportSubject.Of(clone), MessageCode.LodCommandsCopied, list.Name, needs.Level);

		_lists[key] = clone.Name;
	}

	private List<IniDocument> NamespaceInis() => mod.NamespaceGroup.Select(member => member.Ini).ToList();

	private bool Rebind(Needs needs, IniEntry entry)
	{
		if (needs.Spot is { } spot && entry.Is("vb0"))
			return Repoint(entry, RotatedResource(needs, spot, ModAnalysis.ResourceName(entry.ValueCode)));
		if (needs.Texcoord is { } texcoord && entry.Is("vb1"))
			return Repoint(entry, ConvertedResource(needs, texcoord, ModAnalysis.ResourceName(entry.ValueCode)));
		if (!needs.KeepsBlends && entry.Is("vb2"))
			return Repoint(entry, RemappedResource(needs, ModAnalysis.ResourceName(entry.ValueCode)));

		return entry.Is("run") && Repoint(entry, ListOf(needs, entry.ValueCode));
	}

	private static bool Repoint(IniEntry entry, string? to)
	{
		if (to is null)
			return false;

		var from = ModAnalysis.ResourceName(entry.ValueCode);
		entry.ReplaceInValue(entry.ValueCode.LastIndexOf(from, StringComparison.OrdinalIgnoreCase), from.Length, to);

		return true;
	}

	private string? RotatedResource(Needs needs, Spot spot, string name)
	{
		var key = (name, needs.Level, spot);
		if (!_positions.TryGetValue(key, out var rotated))
		{
			rotated = CopyOfResource(needs, name, BufferRole.Position, MessageCode.LodPositionsRotated,
				(data, layout) => PositionRotation.Place(data, layout, spot.Rotation, spot.Offset));
			_positions[key] = rotated;
		}

		return Bound(needs, BufferRole.Position, rotated);
	}

	private string? RemappedResource(Needs section, string name)
	{
		var needs = OwnersNeeds(section, name);
		if (needs.Remap is not { } remap)
			return null;

		var key = (name, needs.Level, needs.RemapKey!);
		if (!_blends.TryGetValue(key, out var remapped))
		{
			remapped = CopyOfResource(needs, name, BufferRole.Blend, MessageCode.LodBlendRemapped,
				(data, layout) => BlendRemapCopy.Apply(data, layout, remap));
			_blends[key] = remapped;
		}

		return Bound(needs, BufferRole.Blend, remapped);
	}

	private Needs OwnersNeeds(Needs needs, string blend)
	{
		if (blendOwners.Of(blend) is not { } owner || owner.Component == needs.Match.Component)
			return needs;

		_bound.Add(needs.Key(BufferRole.Blend));

		var level = owner.Component.Character.Lods.FirstOrDefault(l => l.Level == needs.Level);
		var remap = level is not null && LodMesh.Of(owner.Component, level) is { } lod ? RemapOf(lod) : null;

		return needs with { Match = owner, Remap = remap, RemapKey = BlendRemapCopy.KeyOf(remap) };
	}

	private string? ConvertedResource(Needs needs, VertexLayout target, string name)
	{
		var key = (name, target.Describe());
		if (!_texcoords.TryGetValue(key, out var converted))
		{
			ConversionResult? conversion = null;
			converted = CopyOfResource(needs, name, BufferRole.Texcoord, MessageCode.LodTexcoordConverted,
				(data, layout) => (conversion = ConvertedTexcoords(data, layout, target))?.Data, target.Stride);
			_texcoords[key] = converted;

			if (converted is not null && conversion is not null)
				ReportConversion(converted, conversion);
		}

		return converted;
	}

	private static ConversionResult? ConvertedTexcoords(byte[] data, VertexLayout source, VertexLayout target) =>
		source.SameShape(target) ? null : LayoutConverter.Convert(data, source, target);

	private void ReportConversion(string copy, ConversionResult result)
	{
		var about = new ReportSubject(copy);
		if (result.Filled.Count > 0)
			mod.Report.Change(step, about, MessageCode.Added, string.Join(", ", result.Filled));
		if (result.Dropped.Count > 0)
			mod.Report.Change(step, about, MessageCode.Dropped, string.Join(", ", result.Dropped));
	}

	private string? Bound(Needs needs, BufferRole role, string? copy)
	{
		if (copy is not null)
			_bound.Add(needs.Key(role));

		return copy;
	}

	private string? CopyOfResource(Needs needs, string name, BufferRole role, MessageCode made, Func<byte[], VertexLayout, byte[]?> change, int? stride = null)
	{
		if (NamedBuffer.Find(mod, step, name, mod.NamespaceAnalysis) is not { Resource: { FileName: { } file, FullPath: { } path } resource } buffer)
			return null;

		if (SourceLayouts.For(needs.Match.Component, role, resource, buffer.Declared) is not { } layout)
			return Skipped(needs, role);

		if (!ResourceConversion.CheckReadable(mod, step, resource, layout) || ResourceConversion.ReadWhole(mod, resource, layout) is not { } data)
			return Skipped(needs, role, warned: true);

		if (change(data, layout) is not { } changed)
			return null;

		var holder = mod.OwnerOf(resource.Section);
		var section = new IniSection(SectionNames.Unique(NamespaceInis(), $"{resource.Name}LoD{needs.Level}", "_"));
		var renamed = file.Insert(file.Length - Path.GetExtension(file).Length, "." + section.Name[resource.Name.Length..]);

		SharedBufferWrite.Write(mod, step, resource.Section, holder.Resolve(renamed), changed);
		section.Body.AddRange(resource.Section.Body.Select(node => node.Clone()));
		section.Set("filename", renamed);
		if (stride is { } size)
			section.Set("stride", size.ToString());
		holder.Ini.InsertAfter(resource.Section, section);
		holder.IniEdited(step, ReportSubject.Of(section), made, resource.Name, needs.Level);

		return section.Name;
	}

	private string? Skipped(Needs needs, BufferRole role, bool warned = false)
	{
		if (_reported.Add(needs.Key(role)) && !warned)
			Warn(needs.Match.Component.Owner, needs.Level, role);

		return null;
	}
}
