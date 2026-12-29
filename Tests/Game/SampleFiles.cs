using System.Buffers.Binary;
using System.Globalization;

namespace ZZMI_Hub.Tests.Game;

internal static class SampleFiles
{
	private const string Indices = "indices ";
	private const string Blend = "blend ";
	private const string Bytes = "bytes ";

	private static readonly Dictionary<string, Func<byte[]>> Pictures = new()
	{
		["diffuse"] = () => DdsFile.Srgb(8, (x, y) => (40 + x * 20, 200 - y * 10, 90)),
		["normal"] = () => DdsFile.Plain(8, (x, y) => (x % 2 == 0 ? 153 : 103, y % 2 == 0 ? 153 : 103, 255)),
		["flat normal"] = () => DdsFile.Plain(8, (_, _) => (128, 128, 255)),
		["light map"] = () => DdsFile.Plain(16, (x, y) => (x < 8 ? 40 + y * 4 : 255, y == 0 ? 60 : 0, 20)),
		["material map"] = () => DdsFile.Plain(16, (x, _) => (255, 100 + x * 2, 0)),
		["glow"] = () => DdsFile.Srgb(8, (x, _) => (0, 0, x == 7 ? 200 : 0)),
		["black"] = () => DdsFile.Plain(8, (_, _) => (0, 0, 0)),

		["nearly black"] = () => DdsFile.Plain(1024, (x, y) => (x == 1 && y == 1 ? 200 : 0, 0, 0)),
	};

	public static byte[] Make(string kind)
	{
		if (kind.StartsWith(Indices, StringComparison.Ordinal))
			return IndexBuffer(Number(kind, Indices));

		if (kind.StartsWith(Blend, StringComparison.Ordinal))
			return BlendBuffer(Number(kind, Blend));

		if (kind.StartsWith(Bytes, StringComparison.Ordinal))
			return new byte[Number(kind, Bytes)];

		return Pictures.TryGetValue(kind, out var picture) ? picture() : throw new ArgumentException($"There is no sample file '{kind}'.");
	}

	private static int Number(string kind, string prefix) => int.Parse(kind[prefix.Length..], CultureInfo.InvariantCulture);

	private static byte[] IndexBuffer(int count)
	{
		var buffer = new byte[count * sizeof(uint)];
		for (var i = 0; i < count; i++)
			BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(i * sizeof(uint)), (uint)i);

		return buffer;
	}

	private static byte[] BlendBuffer(int vertices)
	{
		const int Stride = 32;
		const int BonesAt = 4 * sizeof(float);
		const int VerticesPerBone = 6;

		var buffer = new byte[vertices * Stride];
		for (var i = 0; i < vertices; i++)
		{
			var vertex = buffer.AsSpan(i * Stride, Stride);
			BinaryPrimitives.WriteSingleLittleEndian(vertex, 1);
			BinaryPrimitives.WriteUInt32LittleEndian(vertex[BonesAt..], (uint)(i / VerticesPerBone));
		}

		return buffer;
	}
}
