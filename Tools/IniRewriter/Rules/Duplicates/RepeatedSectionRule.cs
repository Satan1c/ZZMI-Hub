using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Duplicates;

public sealed class RepeatedSectionRule : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var same = Repeats(mod).Where(repeat => SameSection.Of(mod, repeat.Section, new ResolvedSection(repeat.First, mod.Ini))).ToList();

		foreach (var (_, section) in same)
		{
			SectionRemoval.Remove(mod.Ini, section);
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.RepeatedSectionRemoved);
		}
	}

	private static IEnumerable<(IniSection First, IniSection Section)> Repeats(ModContext mod)
	{
		var firsts = new Dictionary<string, IniSection>(StringComparer.OrdinalIgnoreCase);

		foreach (var section in mod.Ini.Sections.Where(section => section.Kind.IsPrefixed()))
		{
			if (!firsts.TryAdd(section.Name, section))
				yield return (firsts[section.Name], section);
		}
	}
}
