using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Rules;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts;

public sealed class LayoutRule(FixerIndex? index) : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (index is null)
		{
			mod.Report.Info(step, null, MessageCode.LayoutSkipped);
			return;
		}

		if (fix)
			LayoutConversion.Run(mod, step, index);
		else
			Preview(mod, step, index);
	}

	private static void Preview(ModContext mod, string step, FixerIndex index)
	{
		var copy = mod.Copy();

		foreach (var component in LayoutConversion.Run(copy, step, index))
			mod.Report.Info(step, null, MessageCode.OldLayout, component);

		foreach (var entry in copy.Report.Entries.Where(e => e.Level != ReportLevel.Change))
			mod.Report.AddMissing(entry);
	}
}
