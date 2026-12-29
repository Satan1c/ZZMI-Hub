using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class SetTexturesRuns
{
	public static void Drop(SlotRun run, List<ComponentSections> components)
	{
		foreach (var part in run.Ini.OfKind(IniSectionKind.TextureOverride).ToList())
		{
			foreach (var family in TextureFamily.All)
				DropUnset(run, part, family, components);
		}
	}

	private static void DropUnset(SlotRun run, IniSection part, TextureFamily family, List<ComponentSections> components)
	{
		var entries = part.Walk().ToList();
		var runs = entries.Where(e => family.IsRun(e.Entry)).ToList();
		if (runs.Count == 0 || SetByMate(run, part, family, components))
			return;

		foreach (var line in runs)
		{
			if (Sets(run, entries.TakeWhile(e => e.Entry != line.Entry), family))
				continue;

			line.RemoveWithEmptyBlocks();
			run.Edited(part, MessageCode.SetTexturesDropped, $"`{line.Entry}`");
		}
	}

	private static bool SetByMate(SlotRun run, IniSection part, TextureFamily family, List<ComponentSections> components)
	{
		var owners = components.Where(c => c.Ib.Contains(part)).ToList();

		return run.Ini.OfKind(IniSectionKind.TextureOverride)
			.Where(other => other != part && SharesDraw(part, other, owners))
			.Any(other => Sets(run, other.Walk(), family));
	}

	private static bool SharesDraw(IniSection part, IniSection other, List<ComponentSections> owners)
	{
		var sameHash = Same(part.Setting("hash"), other.Setting("hash"));
		var theirs = Firsts(other);

		if (theirs.Count > 0)
		{
			var own = Firsts(part);
			return sameHash && (own.Count == 0 || own.Any(theirs.Contains));
		}

		return sameHash || owners.Count == 0 || owners.Any(c => Owns(c, other));
	}

	private static List<int> Firsts(IniSection section)
	{
		var firsts = new List<int>();
		if (section.IntSetting("match_first_index") is { } top)
			firsts.Add(top);

		firsts.AddRange(PartBranches.Of(section).Refs.Where(r => r.Location == PartLocation.Branch).Select(r => r.FirstIndex));
		return firsts;
	}

	private static bool Same(string? first, string? second) => first is not null && first.Equals(second, StringComparison.OrdinalIgnoreCase);

	private static bool Owns(ComponentSections component, IniSection section) =>
		component.Position.Concat(component.Blend).Concat(component.Texcoord).Concat(component.Draw).Concat(component.Ib).Contains(section);

	private static bool Sets(SlotRun run, IEnumerable<ScopedEntry> entries, TextureFamily family)
	{
		var seen = new HashSet<IniSection>();
		var reached = DepthFirst.Walk(entries, e => RunsOwnList(e.Entry) && ListOf(run, e.Entry) is { } list && seen.Add(list) ? list.Walk() : []);

		return reached.Any(e => family.Writes(e.Entry.Key) || RunsOwnList(e.Entry) && ListOf(run, e.Entry) is null);
	}

	private static bool RunsOwnList(IniEntry entry) => entry.Is("run") && !ZzmiSlotFix.IsProvided(entry.ValueCode.Trim());

	private static IniSection? ListOf(SlotRun run, IniEntry entry) => ModCommandLists.Find(run, entry.ValueCode.Trim());
}
