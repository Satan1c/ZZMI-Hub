using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;

public sealed class HiddenComponentRule : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		foreach (var component in HiddenComponents.Find(mod))
			Reduction.Apply(mod, step, component);
	}
}
