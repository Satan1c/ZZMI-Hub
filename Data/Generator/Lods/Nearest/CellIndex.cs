using System.Numerics;

namespace ZZMI_Hub.Data.Generator.Lods.Nearest;

internal sealed class CellIndex
{
	private const int AxisBits = 21;
	private const int AxisMask = (1 << AxisBits) - 1;

	private readonly long[] _keys;
	private readonly int[] _slots;
	private readonly int[] _starts;
	private readonly Vector3[] _points;

	public (int X, int Y, int Z) Min { get; }

	public (int X, int Y, int Z) Max { get; }

	public CellIndex(Vector3[] points, float cell)
	{
		var capacity = 16;
		while (capacity < points.Length * 2)
			capacity <<= 1;

		_keys = new long[capacity];
		_slots = new int[capacity];
		_points = new Vector3[points.Length];

		var cells = new int[points.Length];
		var counts = new List<int>();
		var (minX, minY, minZ) = (int.MaxValue, int.MaxValue, int.MaxValue);
		var (maxX, maxY, maxZ) = (int.MinValue, int.MinValue, int.MinValue);

		for (var i = 0; i < points.Length; i++)
		{
			var (x, y, z) = KeyOf(points[i], cell);
			(minX, minY, minZ) = (Math.Min(minX, x), Math.Min(minY, y), Math.Min(minZ, z));
			(maxX, maxY, maxZ) = (Math.Max(maxX, x), Math.Max(maxY, y), Math.Max(maxZ, z));

			var slot = Slot(Pack(x, y, z), insert: true);
			if (_slots[slot] == 0)
			{
				counts.Add(0);
				_slots[slot] = counts.Count;
			}

			cells[i] = _slots[slot] - 1;
			counts[cells[i]]++;
		}

		Min = (minX, minY, minZ);
		Max = (maxX, maxY, maxZ);
		_starts = Offsets(counts);

		var next = (int[])_starts.Clone();
		for (var i = 0; i < points.Length; i++)
			_points[next[cells[i]]++] = points[i];
	}

	public static (int X, int Y, int Z) KeyOf(Vector3 p, float cell) => ((int)MathF.Floor(p.X / cell), (int)MathF.Floor(p.Y / cell), (int)MathF.Floor(p.Z / cell));

	public ReadOnlySpan<Vector3> At(int x, int y, int z)
	{
		var slot = Slot(Pack(x, y, z), insert: false);
		if (_slots[slot] == 0)
			return default;

		var cell = _slots[slot] - 1;
		return _points.AsSpan(_starts[cell], _starts[cell + 1] - _starts[cell]);
	}

	private static int[] Offsets(List<int> counts)
	{
		var starts = new int[counts.Count + 1];
		for (var i = 0; i < counts.Count; i++)
			starts[i + 1] = starts[i] + counts[i];

		return starts;
	}

	private static long Pack(int x, int y, int z) => ((long)(x & AxisMask) << (2 * AxisBits)) | ((long)(y & AxisMask) << AxisBits) | (long)(z & AxisMask);

	private int Slot(long key, bool insert)
	{
		var mask = _keys.Length - 1;
		var slot = (int)(((ulong)key * 0x9E3779B97F4A7C15UL) >> 40) & mask;

		while (_slots[slot] != 0 && _keys[slot] != key)
			slot = (slot + 1) & mask;

		if (_slots[slot] == 0 && insert)
			_keys[slot] = key;

		return slot;
	}
}
