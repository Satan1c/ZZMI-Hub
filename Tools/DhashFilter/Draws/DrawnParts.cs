using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;

namespace ZZMI_Hub.Tools.DhashFilter.Draws;

internal sealed record DrawnPart(ComponentMatch Match, ComponentSnapshot Component, PartSnapshot Part);

internal sealed class DrawnParts
{
	private readonly Dictionary<IniSection, (ComponentMatch Match, ComponentSnapshot Source)> _meshes = [];
	private readonly Dictionary<IniSection, List<HashRef>> _owners = [];

	public static DrawnParts Of(IEnumerable<ModContext> mods, FixerIndex index)
	{
		var parts = new DrawnParts();
		foreach (var mod in mods)
			parts.Add(mod, index);

		return parts;
	}

	public Answer<DrawnPart> Find(IniSection root, IReadOnlyList<BranchScope> scope) =>
		_meshes.TryGetValue(root, out var mesh) ? Find(mesh.Match, mesh.Source, root, scope) : Answer<DrawnPart>.Skip(MessageCode.FilterComponentUnknown);

	public IEnumerable<Answer<DrawnPart>> OfTiedOwners(DrawnPart drawn, IniSection root, IReadOnlyList<BranchScope> scope) =>
		_owners.GetValueOrDefault(root, [])
			.Where(owner => owner.Owner != drawn.Match.Owner)
			.Select(owner => Find(new ComponentMatch(owner.Character, owner.Component.Name, owner.Version.Index), owner.Component, root, scope));

	private static Answer<DrawnPart> Find(ComponentMatch match, ComponentSnapshot mesh, IniSection root, IReadOnlyList<BranchScope> scope)
	{
		if (Newest(match) is not { } newest)
			return Answer<DrawnPart>.Skip(MessageCode.FilterComponentUnknown);

		return PartAt(mesh, root, scope) is { } source && ComponentHashes.Part(newest, source.Class) is { } part
			? Answer<DrawnPart>.Of(new DrawnPart(match, newest, part))
			: Answer<DrawnPart>.Skip(MessageCode.FilterPartUnknown);
	}

	private void Add(ModContext mod, FixerIndex index)
	{
		foreach (var (section, owners) in OwnerTies.Of(mod, index))
			_owners[section] = owners;

		var fingerprint = ModFingerprint.Of(mod, index);

		foreach (var match in fingerprint.Components)
		{
			var sections = ComponentSections.Find(fingerprint, match, mod);
			foreach (var section in sections.Ib.Concat(sections.Blend))
				_meshes[section] = (match, sections.SourceOf(section));
		}

		foreach (var section in mod.Ini.OfKind(IniSectionKind.TextureOverride))
			AddLod(section, fingerprint.LodComponents, index);
	}

	private void AddLod(IniSection section, IReadOnlyList<LodMatch> lods, FixerIndex index)
	{
		if (_meshes.ContainsKey(section) || section.Setting("hash") is not { } hash)
			return;

		var refs = index.Find(hash).Where(r => r.Lod is not null && r.Kind is HashKind.Ib or HashKind.Blend);
		var found = refs
			.Select(r => (Ref: r, Match: lods.FirstOrDefault(lod => lod.Component.Owner == r.Owner)?.Component))
			.FirstOrDefault(x => x.Match is not null);

		if (found.Match is { } match)
			_meshes[section] = (match, found.Ref.Component);
	}

	private static PartSnapshot? PartAt(ComponentSnapshot source, IniSection root, IReadOnlyList<BranchScope> scope) =>
		scope.Select(s => PartBranches.FirstIndex(s.Branch.Condition)).LastOrDefault(index => index is not null) is { } first
			? source.Parts.FirstOrDefault(p => p.FirstIndex == first)
			: PartLookup.Find(source, root);

	private static ComponentSnapshot? Newest(ComponentMatch match)
	{
		var steps = FixerIndex.Lineage(match.Character, match.Version, match.Component).Select(s => s.Component).ToList();
		if (steps.Any(step => step.IsSplit))
			return null;

		var name = steps.Count == 0 ? match.Component : steps[^1].Targets[0].Component;
		return FixerIndex.Component(match.Character.Latest(), name);
	}
}
