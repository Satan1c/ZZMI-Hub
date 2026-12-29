namespace ZZMI_Hub.Core.Buffers.Conversion;

public interface IVertexTransform
{
	IReadOnlyList<string> Reads { get; }

	IReadOnlyList<string> Changes { get; }

	void Apply(VertexBlock block);
}
