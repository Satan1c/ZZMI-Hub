using System.Numerics;
using ZZMI_Hub.Data.Generator.Lods.Frames;

namespace ZZMI_Hub.Data.Generator.Lods.Nearest;

internal sealed class LodNearest
{
	private const float CellShare = 1f / 48;
	private const int NeighboursPerVertex = 6;
	private const int SampleSize = 512;

	private readonly PointGrid _grid;
	private readonly Dictionary<Vector3, int> _first = [];
	private readonly int[]? _origin;
	private float? _spacing;

	public LodNearest(Vector3[] points, int[]? origin = null)
	{
		_origin = origin;
		Diagonal = Cloud.Of(points).Diagonal;
		_grid = new PointGrid(points, Math.Max(Diagonal * CellShare, 1e-6f));

		for (var i = 0; i < points.Length; i++)
			_first.TryAdd(points[i], i);
	}

	public float Diagonal { get; }

	public int? Within(Vector3 point, float range) =>
		_grid.Nearest(point, range) is { } found ? _origin?[_first[found.Point]] ?? _first[found.Point] : null;

	public float Spacing() => _spacing ??= Measure();

	private float Measure()
	{
		var stride = Math.Max(_first.Count / SampleSize, 1);
		var reaches = _first.Keys.Where((_, i) => i % stride == 0)
			.Select(point => _grid.Distance(point, NeighboursPerVertex, Diagonal))
			.OfType<float>()
			.Order()
			.ToList();

		return reaches.Count == 0 ? 0 : reaches[reaches.Count / 2];
	}
}
