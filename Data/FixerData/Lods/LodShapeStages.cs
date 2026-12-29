using System.Numerics;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Lods;

internal static class LodShapeStages
{
	private const float MaxDistanceShare = 0.1f;
	private const float ClearRatio = 2;
	private const float MaxSameFrameDistance = 0.5f;

	public static string?[]? ByShape(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes)
	{
		if (Distance(lod0, lod, lod0Boxes, lodBoxes) is not { } distance)
			return null;

		return Assign(lod0, new string?[lod.Count], distance);
	}

	public static string?[] ByAxisFreeShape(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes,
		string?[] classes)
	{
		if (InOtherFrame(lod0, lod, lod0Boxes, lodBoxes) is not true || AxisFreeDistance(lod0, lod, lod0Boxes, lodBoxes) is not { } distance)
			return classes;

		return Assign(lod0, classes, distance);
	}

	public static string?[] ByNearest(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes,
		string?[] classes,
		Func<PartSnapshot, PartSnapshot, bool> compatible)
	{
		var distance = InOtherFrame(lod0, lod, lod0Boxes, lodBoxes) switch
		{
			true => AxisFreeDistance(lod0, lod, lod0Boxes, lodBoxes),
			false => Distance(lod0, lod, lod0Boxes, lodBoxes),
			null => null,
		};
		if (distance is null)
			return classes;

		var result = (string?[])classes.Clone();
		var pairs = from i in Enumerable.Range(0, lod.Count)
			where result[i] is null
			from j in Enumerable.Range(0, lod0.Count)
			where !classes.Contains(lod0[j].Class) && compatible(lod0[j], lod[i])
			orderby distance(i, j)
			select (I: i, J: j);

		foreach (var (i, j) in pairs)
		{
			if (result[i] is null && !result.Contains(lod0[j].Class))
				result[i] = lod0[j].Class;
		}

		return result;
	}

	private static bool? InOtherFrame(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes)
	{
		if (Distance(lod0, lod, lod0Boxes, lodBoxes) is not { } distance)
			return null;

		return Enumerable.Range(0, lod.Count).All(i => Enumerable.Range(0, lod0.Count).All(j => distance(i, j) > MaxSameFrameDistance));
	}

	private static Func<int, int, float>? Distance(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes)
	{
		if (!Measurable(lod0, lod, lod0Boxes, lodBoxes))
			return null;

		var scale = Vector3.Distance(
			lod0.Select(p => lod0Boxes[p.Class].Min).Aggregate(Vector3.Min),
			lod0.Select(p => lod0Boxes[p.Class].Max).Aggregate(Vector3.Max));

		return scale <= 0 ? null : (i, j) => lod0Boxes[lod0[j].Class].Distance(lodBoxes[lod[i].Class], scale);
	}

	private static Func<int, int, float>? AxisFreeDistance(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes)
	{
		if (!Measurable(lod0, lod, lod0Boxes, lodBoxes))
			return null;

		var useShare = lod0.Concat(lod).All(p => p.IndexCount is not null);
		if (LodAxisFeatures.Of(lod0, lod0Boxes, useShare) is not { } features0 || LodAxisFeatures.Of(lod, lodBoxes, useShare) is not { } features)
			return null;

		return (i, j) => LodAxisFeatures.Distance(features0[j], features[i]);
	}

	private static bool Measurable(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes) =>
		lod0.All(p => lod0Boxes.ContainsKey(p.Class)) && lod.All(p => lodBoxes.ContainsKey(p.Class));

	private static string?[] Assign(IReadOnlyList<PartSnapshot> lod0, string?[] classes, Func<int, int, float> distance)
	{
		var open = Enumerable.Range(0, lod0.Count).Where(j => !classes.Contains(lod0[j].Class)).ToList();
		var chosen = classes.Select((c, i) => c is null ? Nearest(open, j => distance(i, j)) : -1).ToArray();
		var taken = chosen.Where(c => c >= 0).GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();

		return [.. classes.Select((c, i) => c ?? (chosen[i] >= 0 && !taken.Contains(chosen[i]) ? lod0[chosen[i]].Class : null))];
	}

	private static int Nearest(List<int> candidates, Func<int, float> distance)
	{
		var ranked = candidates.Select(j => (Index: j, Distance: distance(j))).OrderBy(x => x.Distance).ToList();
		if (ranked.Count == 0)
			return -1;

		var second = ranked.Count > 1 ? ranked[1].Distance : float.PositiveInfinity;
		return ranked[0].Distance <= MaxDistanceShare && second >= ranked[0].Distance * ClearRatio ? ranked[0].Index : -1;
	}
}
