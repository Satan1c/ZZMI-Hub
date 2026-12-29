using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class BranchPlacements
{
	public static List<Placement> Of(SlotRun run, IniSection part, TextureFamily family)
	{
		var places = new List<Placement> { TextureLines.PlacementOf(run, part, family) };
		var home = places[0].Home;
		var entries = (home == part ? part.Walk() : TextureLines.ScopedWalk(run.Mod, part)).ToList();

		Add(places, entries.Where(e => family.IsRun(e.Entry)), addsRun: false);
		Add(places, entries.Where(e => TextureLines.IsSkinRun(e.Entry) || RunsSkinsOnly(run, part, home, e.Entry, family)), addsRun: true);

		return places;
	}

	private static void Add(List<Placement> places, IEnumerable<ScopedEntry> anchors, bool addsRun)
	{
		foreach (var anchor in anchors)
		{
			if (!places.Exists(p => BranchScopes.Covers(p.Scope, anchor.Scope)))
				places.Add(new Placement(anchor.Section, anchor.Container, anchor.Entry, addsRun) { Scope = anchor.Scope });
		}
	}

	private static bool RunsSkinsOnly(SlotRun run, IniSection part, IniSection home, IniEntry entry, TextureFamily family)
	{
		var lists = PartDrawSite.Reached(run.Mod, entry, [part]);

		return !lists.Contains(home) && !lists.Exists(family.HasRun) && lists.Exists(l => l.Walk().Any(e => TextureLines.IsSkinRun(e.Entry)));
	}
}
