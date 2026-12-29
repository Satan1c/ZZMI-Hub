using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter;

internal sealed class LintStep(IModStep rules, IReadOnlyList<IModStep> checks) : IModStep
{
	public string Name => rules.Name;

	public void Apply(ModContext mod)
	{
		rules.Apply(mod);

		foreach (var check in checks)
			check.Apply(mod);
	}
}
