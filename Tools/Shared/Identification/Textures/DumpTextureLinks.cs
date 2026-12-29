using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Parts;

namespace ZZMI_Hub.Tools.Shared.Identification.Textures;

internal static class DumpTextureLinks
{
	public static void Add(ComponentSections sections, ModContext mod)
	{
		var unlinked = sections.Ib
			.Select(part => (Part: part, Fixer: PartLookup.Find(sections.SourceOf(part), part)))
			.Where(x => x.Fixer is not null && !sections.Textures.Any(t => IsOfClass(t, x.Fixer)))
			.ToList();

		var dumped = Dumped(mod);
		foreach (var (part, fixer) in unlinked)
			Link(sections, part, fixer!, dumped);
	}

	private static void Link(ComponentSections sections, IniSection part, PartSnapshot fixer, List<(IniSection Section, DumpTextureName Name)> dumped)
	{
		var hash = part.Setting("hash");
		var own = dumped.Where(d => d.Name.MeshHash.Equals(hash, StringComparison.OrdinalIgnoreCase)).ToList();

		foreach (var (section, name) in own)
			sections.AddLinked(new TextureSection(section, fixer.Class, name.Slot));
	}

	private static bool IsOfClass(TextureSection texture, PartSnapshot? part) =>
		texture.PartClass.Equals(part?.Class, StringComparison.OrdinalIgnoreCase);

	private static List<(IniSection Section, DumpTextureName Name)> Dumped(ModContext mod) =>
		mod.Ini.OfKind(IniSectionKind.TextureOverride)
			.Select(section => (Section: section, Name: DumpTextureName.Parse(FileOf(mod, section))))
			.Where(x => x.Name is not null)
			.Select(x => (x.Section, x.Name!))
			.ToList();

	private static string? FileOf(ModContext mod, IniSection section) =>
		section.Setting("hash") is not null && section.Value("this") is { } bound && !string.IsNullOrWhiteSpace(bound)
			? mod.ResolveSection(ModAnalysis.ResourceName(bound))?.Section.Value("filename")
			: null;
}
