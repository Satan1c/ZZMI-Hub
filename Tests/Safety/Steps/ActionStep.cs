using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tests.Safety.Steps;

internal sealed class ActionStep(Action<ModContext> action) : IModStep
{
	public string Name => "step";

	public void Apply(ModContext mod) => action(mod);
}
