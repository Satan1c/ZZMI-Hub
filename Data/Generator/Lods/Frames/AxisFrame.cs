using System.Numerics;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator.Lods.Frames;

internal static class AxisFrame
{
	private static readonly int[] Quarters = [0, 90, 180, -90];

	public static readonly IReadOnlyList<sbyte[]> Rotations = BuildRotations();

	public static Vector3 Apply(IReadOnlyList<sbyte> frame, Vector3 v) => new(Pick(frame[0], v), Pick(frame[1], v), Pick(frame[2], v));

	public static sbyte[] Inverse(IReadOnlyList<sbyte> frame)
	{
		var inverse = new sbyte[3];
		for (var i = 0; i < 3; i++)
			inverse[Math.Abs(frame[i]) - 1] = (sbyte)(Math.Sign(frame[i]) * (i + 1));

		return inverse;
	}

	public static LodRotation? ToRotation(IReadOnlyList<sbyte> frame)
	{
		var matrix = Matrix(frame);

		var (x, y, z) = Quarters
			.SelectMany(x => Quarters.SelectMany(y => Quarters.Select(z => (x, y, z))))
			.Where(angles => Matrix(angles).SequenceEqual(matrix))
			.OrderBy(a => new[] { a.x, a.y, a.z }.Count(angle => angle != 0))
			.ThenBy(a => Math.Abs(a.x) + Math.Abs(a.y) + Math.Abs(a.z))
			.ThenBy(a => new[] { a.x, a.y, a.z }.Count(angle => angle < 0))
			.ThenBy(a => a.x)
			.ThenBy(a => a.y)
			.ThenBy(a => a.z)
			.First();

		return x == 0 && y == 0 && z == 0 ? null : new LodRotation { X = x, Y = y, Z = z };
	}

	public static sbyte[] FrameOf(LodRotation rotation) => Rotations.First(frame => ToRotation(frame) == rotation);

	private static float Pick(sbyte entry, Vector3 v) => Math.Sign(entry) * (Math.Abs(entry) switch { 1 => v.X, 2 => v.Y, _ => v.Z });

	private static int[] Matrix(IReadOnlyList<sbyte> frame)
	{
		var matrix = new int[9];
		for (var row = 0; row < 3; row++)
			matrix[row * 3 + Math.Abs(frame[row]) - 1] = Math.Sign(frame[row]);

		return matrix;
	}

	private static int[] Matrix((int X, int Y, int Z) degrees)
	{
		var (cx, sx) = (Cos(degrees.X), Sin(degrees.X));
		var (cy, sy) = (Cos(degrees.Y), Sin(degrees.Y));
		var (cz, sz) = (Cos(degrees.Z), Sin(degrees.Z));

		int[] rx = [1, 0, 0, 0, cx, -sx, 0, sx, cx];
		int[] ry = [cy, 0, sy, 0, 1, 0, -sy, 0, cy];
		int[] rz = [cz, -sz, 0, sz, cz, 0, 0, 0, 1];

		return Multiply(rz, Multiply(ry, rx));
	}

	private static int Cos(int degrees) => degrees switch { 0 => 1, 180 => -1, _ => 0 };

	private static int Sin(int degrees) => degrees switch { 90 => 1, -90 => -1, _ => 0 };

	private static int[] Multiply(int[] a, int[] b)
	{
		var product = new int[9];
		for (var i = 0; i < 9; i++)
			product[i] = Enumerable.Range(0, 3).Sum(k => a[i / 3 * 3 + k] * b[k * 3 + i % 3]);

		return product;
	}

	private static List<sbyte[]> BuildRotations()
	{
		sbyte[][] orders = [[1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1]];

		return [.. orders
			.SelectMany(order => Enumerable.Range(0, 8).Select(signs => (sbyte[])[.. order.Select((axis, i) => (sbyte)((signs >> i & 1) == 0 ? axis : -axis))]))
			.Where(frame => Handedness(frame) > 0)];
	}

	private static int Handedness(IReadOnlyList<sbyte> frame)
	{
		var sign = frame.Aggregate(1, (product, entry) => product * Math.Sign(entry));
		var inversions = (Math.Abs(frame[0]) > Math.Abs(frame[1]) ? 1 : 0) + (Math.Abs(frame[0]) > Math.Abs(frame[2]) ? 1 : 0) + (Math.Abs(frame[1]) > Math.Abs(frame[2]) ? 1 : 0);

		return inversions % 2 == 0 ? sign : -sign;
	}
}
