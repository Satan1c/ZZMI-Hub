using System.Numerics;

namespace ZZMI_Hub.Data.Generator.Lods.Nearest;

internal sealed class PointGrid
{
	private const int BruteForceBelow = 512;

	private readonly CellIndex _cells;
	private readonly Vector3[] _all;
	private readonly float _cell;

	public PointGrid(IEnumerable<Vector3> points, float cell)
	{
		_cell = cell;
		_all = [.. points];
		_cells = new CellIndex(_all, cell);
	}

	public (Vector3 Point, float Distance)? Nearest(Vector3 query, float range)
	{
		var home = CellIndex.KeyOf(query, _cell);
		var best = new Best { Squared = range * range };

		if (_all.Length < BruteForceBelow)
		{
			Closer(_all, query, ref best);
			return best.Result();
		}

		var last = LastRing(home);
		for (var ring = 0; ring <= last && ring * _cell <= range + _cell; ring++)
		{
			Shell(home, ring, query, ref best);

			if (best.Found && best.Squared <= (ring * _cell) * (ring * _cell))
				break;
		}

		return best.Result();
	}

	public float? Distance(Vector3 query, int rank, float range)
	{
		for (var reach = _cell; reach < range + _cell; reach = Math.Min(reach * 2, range + _cell))
		{
			var found = Within(query, Math.Min(reach, range));
			if (found.Count >= rank)
				return found.Order().ElementAt(rank - 1);
		}

		return null;
	}

	private List<float> Within(Vector3 query, float reach)
	{
		var home = CellIndex.KeyOf(query, _cell);
		var cells = (int)MathF.Ceiling(reach / _cell);
		var found = new List<float>();

		for (var dx = -cells; dx <= cells; dx++)
		for (var dy = -cells; dy <= cells; dy++)
		for (var dz = -cells; dz <= cells; dz++)
		{
			foreach (var point in _cells.At(home.X + dx, home.Y + dy, home.Z + dz))
			{
				var distance = Vector3.Distance(query, point);
				if (distance > 0 && distance <= reach)
					found.Add(distance);
			}
		}

		return found;
	}

	private int LastRing((int X, int Y, int Z) home)
	{
		var (min, max) = (_cells.Min, _cells.Max);
		var reach = Math.Max(Math.Max(home.X - min.X, max.X - home.X), Math.Max(Math.Max(home.Y - min.Y, max.Y - home.Y), Math.Max(home.Z - min.Z, max.Z - home.Z)));

		return Math.Max(reach, 0);
	}

	private static void Closer(ReadOnlySpan<Vector3> points, Vector3 query, ref Best best)
	{
		foreach (var point in points)
		{
			var squared = Vector3.DistanceSquared(query, point);
			if (squared < best.Squared || (!best.Found && squared <= best.Squared))
				best = new Best { Point = point, Squared = squared, Found = true };
		}
	}

	private void Shell((int X, int Y, int Z) home, int ring, Vector3 query, ref Best best)
	{
		var (xLow, xHigh) = Span(ring, home.X, _cells.Min.X, _cells.Max.X);
		var (yLow, yHigh) = Span(ring, home.Y, _cells.Min.Y, _cells.Max.Y);
		var (zLow, zHigh) = Span(ring, home.Z, _cells.Min.Z, _cells.Max.Z);

		for (var dx = xLow; dx <= xHigh; dx++)
		for (var dy = yLow; dy <= yHigh; dy++)
		{
			var (x, y) = (home.X + dx, home.Y + dy);

			if (Math.Abs(dx) == ring || Math.Abs(dy) == ring)
			{
				for (var dz = zLow; dz <= zHigh; dz++)
					Closer(_cells.At(x, y, home.Z + dz), query, ref best);

				continue;
			}

			if (-ring >= zLow)
				Closer(_cells.At(x, y, home.Z - ring), query, ref best);

			if (ring <= zHigh)
				Closer(_cells.At(x, y, home.Z + ring), query, ref best);
		}
	}

	private static (int Low, int High) Span(int ring, int home, int min, int max) => (Math.Max(-ring, min - home), Math.Min(ring, max - home));

	private struct Best
	{
		public Vector3 Point;
		public float Squared;
		public bool Found;

		public readonly (Vector3 Point, float Distance)? Result() => Found ? (Point, MathF.Sqrt(Squared)) : null;
	}
}
