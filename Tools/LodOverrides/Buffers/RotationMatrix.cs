using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.LodOverrides.Buffers;

internal sealed class RotationMatrix
{
	private const double Snap = 1e-6;

	private readonly double[] _entries;

	public RotationMatrix(LodRotation rotation)
	{
		var (cx, sx) = CosSin(rotation.X);
		var (cy, sy) = CosSin(rotation.Y);
		var (cz, sz) = CosSin(rotation.Z);

		double[] rx = [1, 0, 0, 0, cx, -sx, 0, sx, cx];
		double[] ry = [cy, 0, sy, 0, 1, 0, -sy, 0, cy];
		double[] rz = [cz, -sz, 0, sz, cz, 0, 0, 0, 1];

		_entries = [.. Multiply(rz, Multiply(ry, rx)).Select(Snapped)];
	}

	public void Apply(Span<double> values)
	{
		Span<double> source = [values[0], values[1], values[2]];
		// Adding 0.0 turns -0 into +0.
		for (var row = 0; row < 3; row++)
			values[row] = _entries[row * 3] * source[0] + _entries[row * 3 + 1] * source[1] + _entries[row * 3 + 2] * source[2] + 0.0;
	}

	private static (double Cos, double Sin) CosSin(float degrees)
	{
		var radians = degrees * Math.PI / 180;
		return (Snapped(Math.Cos(radians)), Snapped(Math.Sin(radians)));
	}

	private static double Snapped(double value) =>
		Math.Abs(value) < Snap ? 0 : Math.Abs(Math.Abs(value) - 1) < Snap ? Math.Sign(value) : value;

	private static double[] Multiply(double[] a, double[] b) =>
		[.. Enumerable.Range(0, 9).Select(i => Enumerable.Range(0, 3).Sum(k => a[i / 3 * 3 + k] * b[k * 3 + i % 3]))];
}
