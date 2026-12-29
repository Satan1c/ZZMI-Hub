using System.Numerics;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Lods;

internal static class LodAxisFeatures
{
	public static float[][]? Of(IReadOnlyList<PartSnapshot> parts, IReadOnlyDictionary<string, PartBox> boxes, bool useShare)
	{
		var min = parts.Select(p => boxes[p.Class].Min).Aggregate(Vector3.Min);
		var max = parts.Select(p => boxes[p.Class].Max).Aggregate(Vector3.Max);
		var size = max - min;
		if (size.Length() <= 0)
			return null;

		var total = parts.Sum(p => p.IndexCount ?? 0);
		var whole = Sorted(size);

		return [.. parts.Select(p => Row(boxes[p.Class], whole, (min + max) / 2, size.Length(), useShare && total > 0 ? (float)(p.IndexCount ?? 0) / total : 0))];
	}

	public static float Distance(float[] a, float[] b) => a.Zip(b, (x, y) => Math.Abs(x - y)).Average();

	private static float[] Row(PartBox box, float[] whole, Vector3 center, float diagonal, float share) =>
		[.. Sorted(box.Max - box.Min).Select((extent, k) => whole[k] > 0 ? extent / whole[k] : 0), Vector3.Distance(box.Centroid, center) / diagonal, share];

	private static float[] Sorted(Vector3 v)
	{
		float[] axes = [v.X, v.Y, v.Z];
		Array.Sort(axes);
		return axes;
	}
}
