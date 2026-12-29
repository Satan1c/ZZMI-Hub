using ZZMI_Hub.Core.Buffers.Conversion;

namespace ZZMI_Hub.Core.Buffers.Dumps;

public interface IDumpReader
{
	List<Vertex> ReadVertices(string file, Func<string, bool>? keep = null);

	uint[] ReadIndices(string file);
}
