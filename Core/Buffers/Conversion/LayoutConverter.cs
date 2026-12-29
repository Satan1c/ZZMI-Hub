using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Core.Buffers.Conversion;

public sealed record ConversionResult(byte[] Data, int VertexCount, IReadOnlyList<string> Filled, IReadOnlyList<string> Dropped);

public static class LayoutConverter
{
	public static ConversionResult Convert(ReadOnlySpan<byte> data, VertexLayout from, VertexLayout to, IVertexTransform? transform = null)
	{
		var count = from.VerticesIn(data);
		var converted = new byte[checked(count * to.Stride)];

		if (count > 0)
			ConvertVertices(data, count, from, to, transform, converted);

		return new ConversionResult(converted, count, Missing(to, from), Missing(from, to));
	}

	private static void ConvertVertices(
		ReadOnlySpan<byte> data, int count, VertexLayout from, VertexLayout to, IVertexTransform? transform, Span<byte> converted)
	{
		RequireConvertible(from, to);
		var conversion = new BlockConversion(from, to, transform);

		foreach (var (first, size) in VertexBlock.Runs(count))
			conversion.Convert(data, first, size, converted.Slice(first * to.Stride, size * to.Stride));
	}

	public static bool LeavesUnchanged(ReadOnlySpan<byte> data, VertexLayout layout, IVertexTransform transform)
	{
		var count = layout.VerticesIn(data);
		if (count == 0)
			return true;

		RequireConvertible(layout);

		var block = new byte[Math.Min(count, VertexBlock.Capacity) * layout.Stride];
		var conversion = new BlockConversion(layout, layout, transform);

		foreach (var (first, size) in VertexBlock.Runs(count))
		{
			var converted = block.AsSpan(0, size * layout.Stride);
			converted.Clear();
			conversion.Convert(data, first, size, converted);

			if (!converted.SequenceEqual(data.Slice(first * layout.Stride, converted.Length)))
				return false;
		}

		return true;
	}

	private static void RequireConvertible(params ReadOnlySpan<VertexLayout> layouts)
	{
		foreach (var layout in layouts)
		{
			if (!layout.Fits)
				throw new ArgumentOutOfRangeException(nameof(layouts));

			foreach (var element in layout.Elements)
				ElementCodec.RequireSupported(element.Format);
		}
	}

	private static List<string> Missing(VertexLayout layout, VertexLayout other) =>
		layout.Elements.Where(e => other.Find(e.Key) is null).Select(e => e.Key).ToList();
}
