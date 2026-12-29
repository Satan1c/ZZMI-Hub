using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.Shared.Identification;

public sealed record TextureSection(IniSection Section, string PartClass, string Slot);

public sealed class ComponentSections
{
	private readonly Dictionary<IniSection, ComponentSnapshot> _origins = [];

	private ComponentSections(ComponentMatch match) => Match = match;

	public ComponentMatch Match { get; }

	public ComponentSnapshot Source => Match.Source!;

	public string Name => Match.Owner;

	public List<IniSection> Position { get; } = [];

	public List<IniSection> Blend { get; } = [];

	public List<IniSection> Texcoord { get; } = [];

	public List<IniSection> Draw { get; } = [];

	public List<IniSection> Ib { get; } = [];

	public List<IniSection> Filtered { get; } = [];

	public List<TextureSection> Textures { get; } = [];

	public static ComponentSections Find(ModFingerprint fingerprint, ComponentMatch match, ModContext mod, bool linkByDumpNames = false)
	{
		var sections = new ComponentSections(match);
		var present = (OverrideMatch o) => mod.Ini.Sections.Contains(o.Override.Section);

		var buffers = fingerprint.For(match).Where(o => o.Ref.Kind != HashKind.Texture && present(o));
		foreach (var found in buffers.GroupBy(o => o.Ref.Kind).SelectMany(sections.Chosen))
			sections.Add(found);

		foreach (var found in fingerprint.Overrides.Where(o => o.Ref.Kind == HashKind.Texture && present(o)))
			sections.AddTextures(found.Override.Section);

		if (linkByDumpNames)
			DumpTextureLinks.Add(sections, mod);

		return sections;
	}

	public HashSet<string> LinkedByName { get; } = new(StringComparer.OrdinalIgnoreCase);

	internal void AddLinked(TextureSection texture)
	{
		if (!Textures.Contains(texture))
			Textures.Add(texture);

		LinkedByName.Add(texture.PartClass);
	}

	private void AddTextures(IniSection section)
	{
		var hash = section.Setting("hash");

		foreach (var part in Source.Parts)
		{
			foreach (var texture in part.Textures.Where(t => t.Hash.Equals(hash, StringComparison.OrdinalIgnoreCase)))
				Textures.Add(new TextureSection(section, part.Class, texture.Slot));
		}
	}

	public ComponentSnapshot SourceOf(IniSection section) => _origins.GetValueOrDefault(section, Source);

	private IEnumerable<OverrideMatch> Chosen(IGrouping<HashKind, OverrideMatch> kind)
	{
		var matched = kind.Where(o => HasHashOf(Source, o)).ToList();

		return matched.Count > 0 ? matched : kind;
	}

	private IEnumerable<ComponentSnapshot> Snapshots => Match.Character.Versions
		.Select((version, index) => index == Match.Version ? null : FixerIndex.Component(version, Match.Component))
		.Reverse()
		.OfType<ComponentSnapshot>()
		.Prepend(Source);

	private static bool HasHashOf(ComponentSnapshot snapshot, OverrideMatch found) =>
		string.Equals(ComponentHashes.Of(snapshot, found.Ref), found.Override.Section.Setting("hash"), StringComparison.OrdinalIgnoreCase);

	private void Add(OverrideMatch found)
	{
		var section = found.Override.Section;

		_origins[section] = Snapshots.First(s => HasHashOf(s, found));

		if (found.Ref.Kind == HashKind.Blend && PartRanges.Has(section) && SkipOnlySections.OnlyHides(section))
			return;

		ListOf(found.Ref.Kind).Add(section);
	}

	private List<IniSection> ListOf(HashKind kind) => kind switch
	{
		HashKind.Position => Position,
		HashKind.Blend => Blend,
		HashKind.Texcoord => Texcoord,
		HashKind.Draw => Draw,
		_ => Ib,
	};
}
