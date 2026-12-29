using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Core.Buffers.Conversion;

internal sealed class BlockConversion
{
	private readonly VertexLayout _from;
	private readonly VertexLayout _to;
	private readonly IVertexTransform? _transform;
	private readonly VertexBlock _block;
	private readonly Column[] _columns;

	public BlockConversion(VertexLayout from, VertexLayout to, IVertexTransform? transform)
	{
		_from = from;
		_to = to;
		_transform = transform;

		var pairs = to.Elements.Select(target => (Target: target, Source: MissingElements.SourceOf(target, from))).ToList();
		var decoded = pairs.Where(p => p.Source is not null && IsDecoded(p.Source, p.Target)).Select(p => p.Source!.Key);

		_block = new VertexBlock(from, [.. transform?.Reads ?? [], .. decoded]);
		_columns = [.. pairs.Select(p => ColumnFor(p.Target, p.Source))];
	}

	private sealed record Column(VertexElement Target, VertexElement? Copied, VertexColumn? Decoded, byte[]? Constant);

	private Column ColumnFor(VertexElement target, VertexElement? source)
	{
		if (source is null)
			return new Column(target, null, null, MissingElements.BytesOf(target));

		return IsDecoded(source, target)
			? new Column(target, null, _block.Find(source.Key), null)
			: new Column(target, source, null, null);
	}

	private bool IsDecoded(VertexElement source, VertexElement target) =>
		source.Format != target.Format || _transform?.Changes.Contains(source.Key, StringComparer.OrdinalIgnoreCase) == true;

	public void Convert(ReadOnlySpan<byte> data, int first, int count, Span<byte> converted)
	{
		_block.Read(data, first, count);
		_transform?.Apply(_block);

		var vertices = data.Slice(first * _from.Stride, count * _from.Stride);
		foreach (var column in _columns)
			Write(column, vertices, count, converted[column.Target.Offset..]);
	}

	private void Write(Column column, ReadOnlySpan<byte> vertices, int count, Span<byte> converted)
	{
		var format = column.Target.Format;

		if (column.Copied is { } source)
			ElementCopy.Column(vertices[source.Offset..], _from.Stride, converted, _to.Stride, format, count);
		else if (column.Decoded is { } decoded)
			ElementCodec.WriteColumn(converted, _to.Stride, format, decoded.Values, decoded.Components);
		else
			Fill(converted, column.Constant, count);
	}

	private void Fill(Span<byte> converted, ReadOnlySpan<byte> element, int count)
	{
		for (var i = 0; i < count; i++)
			element.CopyTo(converted[(i * _to.Stride)..]);
	}
}
