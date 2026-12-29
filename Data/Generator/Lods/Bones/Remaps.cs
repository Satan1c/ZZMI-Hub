using System.Numerics;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;
using ZZMI_Hub.Data.Generator.Lods.Frames;
using ZZMI_Hub.Data.Generator.Lods.Nearest;

namespace ZZMI_Hub.Data.Generator.Lods.Bones;

internal readonly record struct BoneReplacement(IReadOnlyList<BoneLink> Targets, char Rule);

internal static class Remaps
{
	private const double MinCoverage = 0.9;

	public static SortedDictionary<int, BoneReplacement>? Of(ComponentGeometry lod0, ComponentGeometry lod, Placement placement, out bool overlapping)
	{
		overlapping = true;

		var dropped = Drops.Of(lod0.Skins, lod.Skins);
		if (dropped.Count == 0)
			return null;

		var kept = Weights.Used(lod.Skins);
		var moved = Placed(lod0.Positions, placement);
		var result = new SortedDictionary<int, BoneReplacement>();

		var nearest = new LodNearest(lod.Positions);
		var votes = Votes.Of(moved, lod0.Skins, nearest, lod.Skins, dropped);
		overlapping = votes.Coverage >= MinCoverage;
		if (!overlapping)
			return null;

		TakeSplit(result, Splits.Of(
			moved,
			lod0.PartOf,
			lod0.Skins,
			new LodPartNearest(nearest, lod.Positions, lod.PartOf),
			lod.Skins,
			dropped));
		Take(result, 'c', votes.Winners);
		Take(result, 'a', Fallbacks.Cooccurring(lod0.Skins, Open(dropped, result), kept));
		Take(result, 'b', Fallbacks.Nearest(moved, lod0.Skins, Open(dropped, result), kept));

		return result.Count > 0 ? result : null;
	}

	private static List<int> Open(List<int> dropped, SortedDictionary<int, BoneReplacement> decided) => [.. dropped.Where(bone => !decided.ContainsKey(bone))];

	private static void Take(SortedDictionary<int, BoneReplacement> result, char rule, Dictionary<int, int> answers)
	{
		foreach (var (bone, kept) in answers)
			result.TryAdd(bone, new BoneReplacement([new BoneLink { To = kept, Share = 1 }], rule));
	}

	private static void TakeSplit(SortedDictionary<int, BoneReplacement> result, Dictionary<int, IReadOnlyList<BoneLink>> answers)
	{
		foreach (var (bone, targets) in answers)
			result.TryAdd(bone, new BoneReplacement(targets, 's'));
	}

	private static Vector3[] Placed(Vector3[] positions, Placement placement)
	{
		var frame = LodRotation.IsNoneOrNull(placement.Rotation) ? null : AxisFrame.FrameOf(placement.Rotation!);
		var offset = placement.Offset is { } o ? new Vector3(o.X, o.Y, o.Z) : Vector3.Zero;

		return [.. positions.Select(p => (frame is null ? p : AxisFrame.Apply(frame, p)) + offset)];
	}
}
