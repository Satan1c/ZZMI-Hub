using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.Skin;

namespace ZZMI_Hub.Tools.SlotFix.NormalMaps;

internal static class MissingMaps
{
	public static void Run(SlotRun run, List<ComponentSections> components)
	{
		foreach (var (component, part) in components.SelectMany(c => c.Ib.Select(part => (Component: c, Part: part))).ToList())
		{
			if (run.Ini.Sections.Contains(part) && Lacks(run, component, part) && Family(run, part) is { } family)
				SkinTextures.AddFlatNormalMap(run, part, SkinTextures.BodyWithRun(run, part, family), family);
		}
	}

	private static bool Lacks(SlotRun run, ComponentSections component, IniSection part) =>
		PartLookup.Find(component.SourceOf(part), part) is { } fixer
		&& fixer.Textures.Any(t => t.Slot == SlotTexture.NormalMap)
		&& fixer.Textures.Where(t => t.Slot != SlotTexture.NormalMap).All(t => TextureLines.IsSet(run.Mod, part, t.Slot))
		&& !SkinTextures.HasNormalMap(run.Mod, part)
		&& !TextureLines.SetsRegisters(part)
		&& PartDrawSite.Walk(run.Mod, part).All(e => !TextureLines.IsSkinRun(e.Entry));

	private static TextureFamily? Family(SlotRun run, IniSection part) => TextureFamily.All.FirstOrDefault(f => f.Sets(run.Mod, part));
}
