using ZZMI_Hub.Core.Buffers.Conversion;

namespace ZZMI_Hub.Core.Buffers.Dumps;

public sealed class TextDumpReader(Func<string, string> open) : IDumpReader
{
	private const int VertexCapacity = 8;

	public List<Vertex> ReadVertices(string file, Func<string, bool>? keep = null)
	{
		var text = open(file);
		var marker = text.IndexOf(DumpHeader.VertexDataMarker, StringComparison.Ordinal);
		var vertices = new List<Vertex>();
		if (marker < 0)
			return vertices;

		var tail = text.AsSpan(marker);
		foreach (var range in tail.Split('\n'))
		{
			if (!VertexLine.TryParse(tail[range], out var index, out var name, out var semantic, out var values))
				continue;

			var key = string.Concat(name, semantic.IsEmpty ? "0" : semantic);
			if (keep is not null && !keep(key))
				continue;

			var vertexIndex = int.Parse(index);
			while (vertices.Count <= vertexIndex)
				vertices.Add(new Vertex(VertexCapacity));

			vertices[vertexIndex][key] = DumpLines.ParseNumbers(values);
		}

		return vertices;
	}

	public uint[] ReadIndices(string file)
	{
		var indices = new List<uint>();
		var span = open(file).AsSpan();
		foreach (var range in span.Split('\n'))
		{
			var line = span[range].Trim();
			if (DumpLines.IsIndexTriangle(line))
				DumpLines.AddIndices(indices, line);
		}

		return [.. indices];
	}
}
