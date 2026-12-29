using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Core.Buffers.Conversion;

public sealed class Vertex(int capacity = 0) : Dictionary<string, double[]>(capacity, StringComparer.OrdinalIgnoreCase)
{
	public static List<Vertex> DecodeAll(ReadOnlySpan<byte> data, VertexLayout layout, Func<string, bool>? keep = null)
	{
		var elements = layout.Elements.Where(e => keep is null || keep(e.Key)).Select(e => (e.Key, Element: e)).ToList();

		var vertices = new List<Vertex>(layout.VerticesIn(data));
		for (var start = 0; start < data.Length; start += layout.Stride)
			vertices.Add(Decode(data.Slice(start, layout.Stride), elements));

		return vertices;
	}

	private static Vertex Decode(ReadOnlySpan<byte> data, List<(string Key, VertexElement Element)> elements)
	{
		var vertex = new Vertex(elements.Count);
		foreach (var (key, element) in elements)
			vertex[key] = ElementCodec.Read(data[element.Offset..], element.Format);

		return vertex;
	}
}
