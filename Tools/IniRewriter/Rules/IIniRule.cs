using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules;

public interface IIniRule
{
	void Apply(ModContext mod, string step, bool fix);
}
