using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Planning;

public sealed class PlanTarget
{
	public required string Name { get; init; }

	public required ComponentSnapshot? Latest { get; init; }

	public required BoneMap Bones { get; init; }

	public ComponentTarget? SplitTarget { get; init; }
}

public sealed class ComponentPlan
{
	private ComponentPlan(ComponentMatch match, UpgradePath path, List<PlanTarget> targets, BoneMap bonesBeforeSplit)
	{
		Match = match;
		Path = path;
		Targets = targets;
		BonesBeforeSplit = bonesBeforeSplit;
	}

	public BoneMap BonesBeforeSplit { get; }

	public ComponentMatch Match { get; }

	public ComponentSnapshot? From => Match.Source;

	public UpgradePath Path { get; }

	public IReadOnlyList<PlanTarget> Targets { get; }

	public bool IsSplit => Path.Split is not null;

	public PlanTarget? Single => IsSplit ? null : Targets.FirstOrDefault();

	public static ComponentPlan For(ComponentMatch match)
	{
		var path = UpgradePath.Follow(match.Character, match.Version, match.Component);
		var beforeSplit = path.Steps.Where(s => !s.Component.IsSplit).Select(s => (IReadOnlyDictionary<int, BoneLink>)s.Component.Targets[0].Bones).ToList();

		var targets = path.Split is not { } split
			? [new PlanTarget { Name = path.FinalName, Latest = path.Latest, Bones = BoneMap.Compose(beforeSplit) }]
			: split.Component.Targets.Select(t => SplitTarget(match, split, t, beforeSplit)).ToList();

		return new ComponentPlan(match, path, targets, BoneMap.Compose(beforeSplit));
	}

	private static PlanTarget SplitTarget(ComponentMatch match, PathStep split, ComponentTarget target, List<IReadOnlyDictionary<int, BoneLink>> beforeSplit)
	{
		var onward = UpgradePath.Follow(match.Character, split.Transition.To, target.Component);
		var after = onward.Steps.Where(s => !s.Component.IsSplit).Select(s => (IReadOnlyDictionary<int, BoneLink>)s.Component.Targets[0].Bones);

		return new PlanTarget
		{
			Name = onward.FinalName,
			Latest = onward.Latest,
			Bones = BoneMap.Compose(beforeSplit, target.Bones, after),
			SplitTarget = target,
		};
	}
}
