using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static class Pruning
{
	public static void Drop(ModContext mod, string step, FixerIndex? index = null, bool removeSections = true)
	{
		var overrides = mod.Analysis.Overrides;
		var coverage = new SkipCoverage(overrides, Callers(mod.Ini), index);

		var hidden = overrides.Where(info => SkipOnlySections.Is(info.Section) && coverage.IsHidden(info)).ToList();
		var redundant = overrides.Except(hidden).SelectMany(info => info.Entries).Where(coverage.IsRedundant).ToList();

		var removal = new SkipRemoval(mod, step, removeSections);
		removal.RemoveLines(redundant);

		var held = new HeldSections(mod);
		removal.Remove(hidden.Where(info => !held.Holds(info.Section)).SelectMany(info => info.Entries).Where(line => ComponentBlend.IsSkip(line.Entry)));
	}

	private static ILookup<string, IniSection> Callers(IniDocument ini) =>
		ini.Sections
			.SelectMany(section => section.Walk().Where("run").Select(call => (Name: call.Entry.ValueCode, Section: section)))
			.ToLookup(caller => caller.Name, caller => caller.Section, StringComparer.OrdinalIgnoreCase);
}
