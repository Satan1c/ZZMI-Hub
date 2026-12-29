using System.Runtime.InteropServices;

namespace ZZMI_Hub.Core.Buffers;

public static class IndexBuffer
{
	public static int IndexSize(string? format) =>
		format is not null && format.Contains("R16", StringComparison.OrdinalIgnoreCase) ? 2 : 4;

	public static uint[] Read(ReadOnlySpan<byte> data, string? format)
	{
		if (IndexSize(format) == sizeof(uint))
			return MemoryMarshal.Cast<byte, uint>(data).ToArray();

		var narrow = MemoryMarshal.Cast<byte, ushort>(data);
		var indices = new uint[narrow.Length];
		for (var i = 0; i < indices.Length; i++)
			indices[i] = narrow[i];

		return indices;
	}

	public static byte[] Write(ReadOnlySpan<uint> indices, string? format)
	{
		if (IndexSize(format) == sizeof(uint))
			return MemoryMarshal.AsBytes(indices).ToArray();

		var data = new byte[indices.Length * sizeof(ushort)];
		var narrow = MemoryMarshal.Cast<byte, ushort>(data);
		for (var i = 0; i < indices.Length; i++)
			narrow[i] = checked((ushort)indices[i]);

		return data;
	}
}
