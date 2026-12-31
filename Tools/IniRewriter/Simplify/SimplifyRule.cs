using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.IniRewriter.Rules;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify;

public sealed class SimplifyRule(bool reorderDraws = true) : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		var simplifier = new SectionSimplifier(Conditions.Of(mod), reorderDraws);
		var found = new List<(IniSection Section, Change Change)>();

		foreach (var section in mod.Ini.Sections.ToList())
			found.AddRange(simplifier.Run(fix ? section : section.Clone()).Select(change => (section, change)));

		if (fix)
			Report(mod, step, found.Select(f => f.Change).ToList());
		else
			Advise(mod, step, found);
	}

	private static void Report(ModContext mod, string step, List<Change> changes)
	{
		var conditions = changes.Count(c => c.IsCondition);
		var others = changes.Count - conditions;

		if (conditions > 0 && others > 0)
			mod.IniEdited(step, null, MessageCode.Simplified, conditions, others);
		else if (conditions > 0)
			mod.IniEdited(step, null, MessageCode.SimplifiedConditions, conditions);
		else if (others > 0)
			mod.IniEdited(step, null, MessageCode.SimplifiedOther, others);
	}

	private static void Advise(ModContext mod, string step, List<(IniSection Section, Change Change)> found)
	{
		foreach (var (section, change) in found)
			mod.Report.Info(step, new ReportSubject(section.Name, change.Line), MessageCode.SimplifyAdvised, change.Text);
	}
}
