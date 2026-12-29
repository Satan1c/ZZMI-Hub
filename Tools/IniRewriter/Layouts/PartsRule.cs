using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Rules;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts;

public sealed class PartsRule(FixerIndex? index) : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (fix && index is not null)
			LayoutConversion.RunParts(mod, step, index);
	}
}
