using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Core.Buffers.Conversion;

public sealed class VertexBlock(VertexLayout layout, IEnumerable<string> keys)
{
	public const int Capacity = 256;

	private readonly VertexColumn[] _columns =
	[
		.. keys.Distinct(StringComparer.OrdinalIgnoreCase).Select(layout.FindLast).OfType<VertexElement>().Select(e => new VertexColumn(e)),
	];

	public int Count { get; private set; }

	public static IEnumerable<(int First, int Count)> Runs(int vertices)
	{
		for (var first = 0; first < vertices; first += Math.Min(Capacity, vertices - first))
			yield return (first, Math.Min(Capacity, vertices - first));
	}

	public VertexColumn? Find(string key)
	{
		foreach (var column in _columns)
		{
			if (column.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
				return column;
		}

		return null;
	}

	public void Read(ReadOnlySpan<byte> data, int first, int count)
	{
		Count = count;

		var vertices = data.Slice(first * layout.Stride, count * layout.Stride);
		foreach (var column in _columns)
			column.Read(vertices, layout.Stride, count);
	}
}
