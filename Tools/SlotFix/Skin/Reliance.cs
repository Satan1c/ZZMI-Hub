using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.Overrides;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal static class SkinReliance
{
	public static bool Any(SlotRun run, ComponentSections component) =>
		component.Ib.Concat(component.Blend).Where(run.Ini.Sections.Contains).Any(part => Relies(run, part));

	public static bool AnyFiltered(SlotRun run, ComponentSections component, IniSection texture) =>
		component.Filtered.Where(run.Ini.Sections.Contains).Any(part => ChecksTextures(run, part) && MayTake(component, part, texture));

	private static bool MayTake(ComponentSections component, IniSection part, IniSection texture) =>
		PartLookup.Find(component.SourceOf(part), part) is not { Textures.Count: > 0 } fixer
		|| component.Textures.Any(t => t.Section == texture && TextureOverrides.Belongs(t, fixer));

	private static bool ChecksTextures(SlotRun run, IniSection part) =>
		RunsSkinList(run, part)
		|| PartDrawSite.Reach(run.Mod, part).Where("checktextureoverride").Any(e => SlotTexture.GuardsMainTextures(e.Entry.ValueCode.Trim()));

	private static bool Relies(SlotRun run, IniSection part) =>
		!TextureFamily.All.Any(f => f.Sets(run.Mod, part)) && RunsSkinList(run, part);

	private static bool RunsSkinList(SlotRun run, IniSection part) =>
		PartDrawSite.Reach(run.Mod, part).Any(e => TextureLines.IsSkinRun(e.Entry));
}
