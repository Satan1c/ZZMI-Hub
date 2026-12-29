using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Core.Buffers.Conversion;

internal static class MissingElements
{
	private static readonly double[] FullWeight = [1, 0, 0, 0];

	public static VertexElement? SourceOf(VertexElement target, VertexLayout from) =>
		from.FindLast(target.Key) ?? target.Semantic.ToUpperInvariant() switch
		{
			"TEXCOORD" => from.FindLast("TEXCOORD0"),
			"COLOR" => from.FindLast("COLOR0"),
			_ => null,
		};

	public static byte[] BytesOf(VertexElement target)
	{
		var bytes = new byte[target.Format.ByteSize];
		if (target.Semantic.ToUpperInvariant() is "BLENDWEIGHT" or "BLENDWEIGHTS")
			ElementCodec.Write(bytes, target.Format, FullWeight);

		return bytes;
	}
}
