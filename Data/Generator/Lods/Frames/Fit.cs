using System.Numerics;
using ZZMI_Hub.Data.Generator.Lods.Nearest;

namespace ZZMI_Hub.Data.Generator.Lods.Frames;

internal sealed class Fit
{
	private const int MaxSample = 1500;
	private const int RankedStarts = 6;

	private const float ExtentTolerance = 0.25f;
	private const float FlatTolerance = 0.05f;
	private const float CentreTolerance = 0.1f;
	private const float PairRange = 0.15f;

	public readonly record struct Result(float Residual, float Scale, Vector3 Offset);

	private readonly Vector3[] _source;
	private readonly Cloud _from;
	private readonly Cloud _to;
	private readonly Lazy<PointGrid> _grid;
	private readonly Lazy<PointGrid> _sourceGrid;
	private readonly Vector3[] _lod;

	private Fit(IReadOnlyList<Vector3> lod0, IReadOnlyList<Vector3> lod, Cloud from, Cloud to)
	{
		_source = Sample(lod0);
		_lod = Sample(lod);
		_from = from;
		_to = to;
		_grid = new Lazy<PointGrid>(() => new PointGrid(lod, to.Diagonal / 48));
		_sourceGrid = new Lazy<PointGrid>(() => new PointGrid(lod0, from.Diagonal / 48));
	}

	public float Diagonal => _from.Diagonal;

	private float Range => PairRange * _from.Diagonal;

	public static Fit? Of(IReadOnlyList<Vector3> lod0, IReadOnlyList<Vector3> lod)
	{
		var from = Cloud.Of(lod0);
		var to = Cloud.Of(lod);

		return from.Diagonal <= 0 || to.Diagonal <= 0 ? null : new Fit(lod0, lod, from, to);
	}

	public List<sbyte[]> Candidates()
	{
		var scale = _to.Diagonal / _from.Diagonal;
		var ranked = AxisFrame.Rotations.Skip(1).OrderBy(frame => BoxError(_from.In(frame), scale)).Take(RankedStarts);

		return [.. AxisFrame.Rotations.Take(1).Concat(ranked)];
	}

	public Result In(sbyte[] frame)
	{
		var points = _source.Select(p => AxisFrame.Apply(frame, p)).ToArray();

		var scale = _to.Diagonal / _from.Diagonal;
		var shift = _to.Centre - _from.In(frame).Centre * scale;
		var residual = Converge.Run(points, _grid.Value, Range, ref scale, ref shift);

		return new Result(residual, scale, OffsetOf(points, scale, shift));
	}

	public Result BackIn(sbyte[] frame, float tolerance)
	{
		var back = AxisFrame.Inverse(frame);
		var points = _lod.Select(p => AxisFrame.Apply(back, p)).ToArray();

		var (low, high) = (1 / (1 + tolerance), 1 / (1 - tolerance));
		var scale = Math.Clamp(_from.Diagonal / _to.Diagonal, low, high);
		var shift = _from.Centre - _to.In(back).Centre * scale;
		var residual = Converge.Run(points, _sourceGrid.Value, Range, ref scale, ref shift, low, high);

		var turned = _source.Select(p => AxisFrame.Apply(frame, p)).ToArray();
		var forward = 1 / scale;

		return new Result(residual, forward, OffsetOf(turned, forward, -AxisFrame.Apply(frame, shift) * forward));
	}

	public bool Holds(sbyte[] frame, float slack)
	{
		var turned = _from.In(frame);
		var margin = Vector3.One * slack * _from.Diagonal;

		var (low, high) = (turned.Min - margin, turned.Max + margin);

		return Vector3.Min(low, _to.Min) == low && Vector3.Max(high, _to.Max) == high;
	}

	public bool Resembles(sbyte[] frame, Result fit, bool checkSize = true)
	{
		var turned = _from.In(frame);
		var floor = FlatTolerance * _from.Diagonal;

		var sized = !checkSize || (SameExtent(_to.Size.X, turned.Size.X, floor) && SameExtent(_to.Size.Y, turned.Size.Y, floor) && SameExtent(_to.Size.Z, turned.Size.Z, floor));

		return sized && (turned.Centre + fit.Offset - _to.Centre).Length() <= CentreTolerance * _to.Diagonal;
	}

	private static bool SameExtent(float actual, float expected, float floor) =>
		Math.Abs(actual - expected) <= Math.Max(ExtentTolerance * expected, floor);

	public float UnmovedResidual() => Converge.Residual(_source, _grid.Value, 1, Vector3.Zero, Range);

	private static Vector3 OffsetOf(Vector3[] turned, float scale, Vector3 shift) =>
		(scale - 1) * (turned.Aggregate(Vector3.Zero, (sum, p) => sum + p) / turned.Length) + shift;

	private float BoxError(Cloud rotated, float scale) =>
		(rotated.Size * scale - _to.Size).Length()
		+ ((rotated.Mean - rotated.Centre) * scale - (_to.Mean - _to.Centre)).Length();

	private static Vector3[] Sample(IReadOnlyList<Vector3> points)
	{
		if (points.Count <= MaxSample)
			return [.. points];

		var step = (double)points.Count / MaxSample;
		return [.. Enumerable.Range(0, MaxSample).Select(i => points[(int)(i * step)])];
	}
}
