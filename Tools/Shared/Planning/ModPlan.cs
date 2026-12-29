using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Planning;

public sealed class ModPlan
{
	private ModPlan(ModFingerprint fingerprint, List<(ComponentPlan Plan, ComponentResources Resources)> components)
	{
		Fingerprint = fingerprint;
		Components = components;
	}

	public ModFingerprint Fingerprint { get; }

	public IReadOnlyList<(ComponentPlan Plan, ComponentResources Resources)> Components { get; }

	public ComponentPlan For(ComponentMatch match) => Components.First(c => c.Plan.Match == match).Plan;

	public static ModPlan Of(ModContext mod, FixerIndex index)
	{
		var fingerprint = ModFingerprint.Of(mod, index);
		return new ModPlan(fingerprint, fingerprint.Components
			.Select(match => (ComponentPlan.For(match), ComponentResources.Find(fingerprint, match)))
			.ToList());
	}
}

public static class ModPlanExtensions
{
	public static ModPlan Plan(this ModContext mod, FixerIndex index) => mod.Feature(m => ModPlan.Of(m, index));
}
