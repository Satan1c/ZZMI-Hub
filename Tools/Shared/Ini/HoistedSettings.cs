using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Ini;

public static class HoistedSettings
{
	public static void Apply(ModContext mod, string step, IniSection section)
	{
		foreach (var hoisted in Hoist(section))
			mod.IniEdited(step, ReportSubject.Of(section, hoisted), MessageCode.Added, $"`{hoisted}`");
	}

	private static List<IniEntry> Hoist(IniSection section)
	{
		var nested = section.Walk().Where(e => e.IsConditional && IsSetting(e.Entry)).ToList();
		if (nested.Count == 0 || Conflicts(section, nested))
			return [];

		var added = nested.GroupBy(e => e.Entry.Key, StringComparer.OrdinalIgnoreCase)
			.Where(g => !section.Body.OfType<IniEntry>().Any(e => e.Is(g.Key)))
			.Select(g => IniNodes.Fresh(g.First().Entry))
			.ToList();

		foreach (var line in nested)
			line.RemoveWithEmptyBlocks();

		section.Body.InsertRange(InsertAt(section), added);
		return added;
	}

	private static bool IsSetting(IniEntry entry) => OverrideKeys.IsSetting(entry.Key) && !entry.Is("handling");

	private static bool Conflicts(IniSection section, List<ScopedEntry> nested)
	{
		var top = section.Body.OfType<IniEntry>().Where(IsSetting);

		return nested.Select(e => e.Entry).Concat(top)
			.GroupBy(e => e.Key, StringComparer.OrdinalIgnoreCase)
			.Any(g => g.Select(e => e.ValueCode.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1);
	}

	private static int InsertAt(IniSection section)
	{
		var last = section.Body.FindLastIndex(n => n is IniEntry e && OverrideKeys.IsSetting(e.Key));
		if (last >= 0)
			return last + 1;

		var first = section.Body.FindIndex(n => n is not (IniBlank or IniComment));
		return first >= 0 ? first : section.Body.Count;
	}
}
