using System.Numerics;
using ZZMI_Hub.Data.Generator.Lods.Nearest;

namespace ZZMI_Hub.Data.Generator.Lods.Frames;

internal static class Converge
{
	private const int Iterations = 12;
	private const double KeptShare = 0.9;

	private readonly record struct Pair(Vector3 Point, Vector3? Match, float Distance);

	public static float Run(Vector3[] points, PointGrid grid, float range, ref float scale, ref Vector3 shift, float low = 0.5f, float high = 2f)
	{
		for (var i = 0; i < Iterations; i++)
		{
			if (!Refit(Pairs(points, grid, scale, shift, range), low, high, out var next))
				break;

			(scale, shift) = next;
		}

		return Residual(points, grid, scale, shift, range);
	}

	public static float Residual(Vector3[] points, PointGrid grid, float scale, Vector3 shift, float range)
	{
		var kept = Kept(Pairs(points, grid, scale, shift, range));
		if (kept.Length == 0)
			throw new InvalidOperationException("No points are left to measure a residual from.");

		double sum = 0;
		foreach (var pair in kept)
			sum += pair.Distance * pair.Distance;

		return MathF.Sqrt((float)(sum / kept.Length));
	}

	private static Pair[] Pairs(Vector3[] points, PointGrid grid, float scale, Vector3 shift, float range)
	{
		var pairs = new Pair[points.Length];
		for (var i = 0; i < points.Length; i++)
		{
			var p = points[i];
			pairs[i] = grid.Nearest(p * scale + shift, range) is var (match, distance) ? new Pair(p, match, distance) : new Pair(p, null, range);
		}

		return pairs;
	}

	private static Pair[] Kept(Pair[] pairs)
	{
		var order = new int[pairs.Length];
		for (var i = 0; i < order.Length; i++)
			order[i] = i;

		Array.Sort(order, (a, b) => pairs[a].Distance.CompareTo(pairs[b].Distance) is var c and not 0 ? c : a.CompareTo(b));

		var kept = new Pair[(int)(pairs.Length * KeptShare)];
		for (var i = 0; i < kept.Length; i++)
			kept[i] = pairs[order[i]];

		return kept;
	}

	private static bool Refit(Pair[] pairs, float low, float high, out (float Scale, Vector3 Shift) fit)
	{
		fit = default;
		var kept = Kept(pairs).Where(p => p.Match is not null).ToArray();
		if (kept.Length < 4)
			return false;

		Vector3 sumPoint = Vector3.Zero, sumMatch = Vector3.Zero;
		foreach (var pair in kept)
		{
			sumPoint += pair.Point;
			sumMatch += pair.Match!.Value;
		}

		var (meanPoint, meanMatch) = (sumPoint / kept.Length, sumMatch / kept.Length);

		double spread = 0, product = 0;
		foreach (var pair in kept)
		{
			spread += (pair.Point - meanPoint).LengthSquared();
			product += Vector3.Dot(pair.Point - meanPoint, pair.Match!.Value - meanMatch);
		}

		if ((float)spread <= 0)
			return false;

		var scale = Math.Clamp((float)product / (float)spread, low, high);
		fit = (scale, meanMatch - scale * meanPoint);

		return true;
	}
}
