using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Core.Buffers.Conversion;

public sealed class VertexColumn(VertexElement element)
{
	private readonly double[] _values = new double[VertexBlock.Capacity * element.Format.Components];
	private int _count;

	public string Key { get; } = element.Key;

	public int Components { get; } = element.Format.Components;

	public Span<double> Values => _values.AsSpan(0, _count * Components);

	public Span<double> Of(int vertex) => _values.AsSpan(vertex * Components, Components);

	internal void Read(ReadOnlySpan<byte> vertices, int stride, int count)
	{
		_count = count;
		ElementCodec.ReadColumn(vertices[element.Offset..], stride, element.Format, Values);
	}
}
