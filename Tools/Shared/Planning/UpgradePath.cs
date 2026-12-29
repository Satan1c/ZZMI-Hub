using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Planning;

public sealed record PathStep(VersionTransition Transition, ComponentTransition Component);

public sealed class UpgradePath
{
	private UpgradePath(List<PathStep> steps, string finalName, ComponentSnapshot? latest)
	{
		Steps = steps;
		FinalName = finalName;
		Latest = latest;
	}

	public IReadOnlyList<PathStep> Steps { get; }

	public PathStep? Split => Steps.Count > 0 && Steps[^1].Component.IsSplit ? Steps[^1] : null;

	public string FinalName { get; }

	public ComponentSnapshot? Latest { get; }

	public static UpgradePath Follow(CharacterHistory character, int version, string component)
	{
		var steps = FixerIndex.Lineage(character, version, component)
			.Select(s => new PathStep(s.Transition, s.Component))
			.ToList();

		var split = steps.Count > 0 && steps[^1].Component.IsSplit;
		var finalName = steps.Count == 0 || split ? component : steps[^1].Component.Targets[0].Component;
		var latest = split ? null : FixerIndex.Component(character.Latest(), finalName);
		return new UpgradePath(steps, finalName, latest);
	}
}
