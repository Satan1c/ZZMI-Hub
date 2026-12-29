using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Branches;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal sealed record SkinSite(IniSection List, List<SwapBranch> Branches)
{
	public static SkinSite? Of(SlotRun run, IniSection part)
	{
		var sites = part.Walk().Where("run")
			.Select(call => run.Mod.ResolveSection(call.Entry.ValueCode.Trim())?.Section)
			.OfType<IniSection>()
			.Where(list => list.Kind == IniSectionKind.CommandList && run.Ini.Sections.Contains(list) && !PartDrawSite.SharedWithOtherParts(run.Mod, part, [list]))
			.Distinct()
			.Select(list => new SkinSite(list, [.. SwapBranch.Of(list.Body).Where(b => SkinRun(b) is not null)]))
			.Where(site => site.Branches.Count > 0)
			.ToList();

		return sites is [var only] ? only : null;
	}

	public static SkinSite? Direct(IniSection part)
	{
		if (part.Walk().Any(e => TextureFamily.All.Any(f => f.IsRun(e.Entry))))
			return null;

		var branches = SwapBranch.Of(part.Body).Where(b => SkinRun(b) is not null).ToList();

		return branches.Count > 0 ? new SkinSite(part, branches) : null;
	}

	public Placement PlacementIn(SwapBranch branch) => new(List, branch.Body, SkinRun(branch), AddsRun: true);

	public static IniEntry? SkinRun(SwapBranch branch) => branch.Body.OfType<IniEntry>().FirstOrDefault(TextureLines.IsSkinRun);
}
