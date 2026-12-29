using System.Buffers.Binary;

namespace ZZMI_Hub.Tests.Game;

internal static class DdsFile
{
	private const int HeaderEnd = 128;
	private const int Dx10HeaderSize = 20;
	private const uint Dx10 = 0x30315844;
	private const uint Rgba8Srgb = 29;

	public static byte[] Plain(int size, Func<int, int, (int R, int G, int B)> pixel) => Make(size, srgb: false, pixel);

	public static byte[] Srgb(int size, Func<int, int, (int R, int G, int B)> pixel) => Make(size, srgb: true, pixel);

	private static byte[] Make(int size, bool srgb, Func<int, int, (int R, int G, int B)> pixel)
	{
		var pixels = Pixels(size, pixel);
		var start = HeaderEnd + (srgb ? Dx10HeaderSize : 0);
		var file = new byte[start + pixels.Length];
		pixels.CopyTo(file, start);

		"DDS "u8.CopyTo(file);
		Write(file, 4, 124);
		Write(file, 12, (uint)size);
		Write(file, 16, (uint)size);
		Write(file, 28, 1);
		Write(file, 76, 32);

		if (srgb)
			DescribeDx10(file);
		else
			DescribeMasks(file);

		return file;
	}

	private static void DescribeDx10(byte[] file)
	{
		Write(file, 80, 0x4);
		Write(file, 84, Dx10);
		Write(file, HeaderEnd, Rgba8Srgb);
	}

	private static void DescribeMasks(byte[] file)
	{
		Write(file, 80, 0x40);
		Write(file, 88, 32);
		Write(file, 92, 0xFF);
	}

	private static byte[] Pixels(int size, Func<int, int, (int R, int G, int B)> pixel)
	{
		var pixels = new byte[size * size * 4];
		for (var i = 0; i < size * size; i++)
		{
			var (r, g, b) = pixel(i % size, i / size);
			new[] { (byte)r, (byte)g, (byte)b, byte.MaxValue }.CopyTo(pixels, i * 4);
		}

		return pixels;
	}

	private static void Write(byte[] file, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(at), value);
}
