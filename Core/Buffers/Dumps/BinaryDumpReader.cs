using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Buffers.Dumps;

public sealed class BinaryDumpReader(DumpHeader header, Func<string, byte[]> open) : IDumpReader
{
	public List<Vertex> ReadVertices(string file, Func<string, bool>? keep = null)
	{
		var layout = header.Layout;
		var data = open(file);
		if (layout.Stride <= 0 || data.Length % layout.Stride != 0)
			throw new InvalidDataException($"{file}: {Plural.Count(data.Length, "byte is", "bytes are")} not whole vertices of {layout.Stride}");

		var count = data.Length / layout.Stride;
		if (header.Int("vertex count") is { } declared && declared != count)
			throw new InvalidDataException($"{file}: {Plural.Count(count, "vertex", "vertices")} where the .fmt declares {declared}");

		return Vertex.DecodeAll(data, layout, keep);
	}

	public uint[] ReadIndices(string file)
	{
		var format = header.Fields.GetValueOrDefault("format");
		var size = IndexBuffer.IndexSize(format);
		var data = open(file);
		if (data.Length % size != 0)
			throw new InvalidDataException($"{file}: {Plural.Count(data.Length, "byte is", "bytes are")} not whole indices of {size}");

		return IndexBuffer.Read(data, format);
	}
}
