using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public sealed class SkipRemoval(ModContext mod, string step, bool removeSections)
{
	public void Remove(IEnumerable<ScopedEntry> lines)
	{
		foreach (var section in lines.GroupBy(line => line.Section).ToList())
		{
			if (removeSections && SkipOnlySections.Is(section.Key))
				RemoveSection(section.Key);
			else
				RemoveLines(section);
		}
	}

	public void RemoveLines(IEnumerable<ScopedEntry> lines)
	{
		foreach (var line in lines.DistinctBy(line => line.Entry).ToList())
		{
			line.RemoveWithEmptyBlocks();
			EmptyTails.Trim(line);
			mod.IniEdited(step, ReportSubject.Of(line.Section, line.Entry), MessageCode.Dropped, "redundant `handling = skip`");
		}
	}

	private void RemoveSection(IniSection section)
	{
		SectionRemoval.Remove(mod.Ini, section);
		mod.IniEdited(step, ReportSubject.Of(section), MessageCode.Dropped, "the section: all it does is a redundant `handling = skip`");
	}
}
