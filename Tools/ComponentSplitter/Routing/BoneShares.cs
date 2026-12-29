using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.ComponentSplitter.Routing;

internal sealed class BoneShares
{
	private const int DirectLimit = 256;

	private readonly ComponentPlan _plan;
	private readonly Entry[] _direct;

	public BoneShares(ComponentPlan plan)
	{
		_plan = plan;
		_direct = [.. Enumerable.Range(0, DirectLimit).SelectMany(bone => Enumerable.Range(0, plan.Targets.Count).Select(target => Find(bone, target)))];
	}

	public readonly record struct Entry(bool Has, double Share);

	public Entry Of(int bone, int target) =>
		(uint)bone < DirectLimit ? _direct[bone * _plan.Targets.Count + target] : Find(bone, target);

	private Entry Find(int bone, int target) =>
		_plan.Targets[target].SplitTarget?.Bones.TryGetValue(_plan.BonesBeforeSplit[bone], out var link) == true
			? new Entry(true, link.Share)
			: new Entry(false, 0);
}
