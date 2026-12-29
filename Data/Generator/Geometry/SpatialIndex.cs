using System.Numerics;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal readonly record struct VertexRef(int Component, int Vertex);

internal sealed class SpatialIndex
{
	private const float Cell = 1e-4f;

	private readonly Dictionary<(long, long, long), List<VertexRef>> _cells = [];

	public void Add(Vector3 position, VertexRef vertex)
	{
		var key = KeyOf(position);
		if (!_cells.TryGetValue(key, out var bucket))
			_cells[key] = bucket = [];

		bucket.Add(vertex);
	}

	public void Near(Vector3 position, List<VertexRef> found)
	{
		found.Clear();
		var key = KeyOf(position);
		if (_cells.TryGetValue(key, out var exact))
		{
			found.AddRange(exact);
			return;
		}

		for (var dx = -1; dx <= 1; dx++)
		for (var dy = -1; dy <= 1; dy++)
		for (var dz = -1; dz <= 1; dz++)
		{
			if ((dx != 0 || dy != 0 || dz != 0)
				&& _cells.TryGetValue((key.Item1 + dx, key.Item2 + dy, key.Item3 + dz), out var bucket))
				found.AddRange(bucket);
		}
	}

	private static (long, long, long) KeyOf(Vector3 p) =>
		((long)MathF.Round(p.X / Cell), (long)MathF.Round(p.Y / Cell), (long)MathF.Round(p.Z / Cell));
}
