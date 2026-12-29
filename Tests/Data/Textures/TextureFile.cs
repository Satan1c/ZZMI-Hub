using System.Buffers.Binary;
using System.Text;
using ZZMI_Hub.Core.Textures.Dds;
using ZZMI_Hub.Core.Textures.Slots;

namespace ZZMI_Hub.Tests.Data.Textures;

internal static class TextureFile
{
	public const int HeaderBytes = 148;

	private const uint FourCcFlag = 0x4;
	private const uint RgbFlag = 0x40;

	public static byte[] Dx10(int format, int width, int height, byte[] pixels)
	{
		var extra = new byte[20];
		Write(extra, 0, (uint)format);

		return [.. Header(width, height, FourCcFlag, "DX10"), .. extra, .. pixels];
	}

	public static byte[] FourCc(string code, int width, int height, byte[] pixels) => [.. Header(width, height, FourCcFlag, code), .. pixels];

	public static byte[] Masked(int bits, uint redMask, int width, int height, byte[] pixels, uint flags = RgbFlag)
	{
		var header = Header(width, height, flags, "\0\0\0\0");
		Write(header, 88, (uint)bits);
		Write(header, 92, redMask);

		return [.. header, .. pixels];
	}

	public static Picture? Open(byte[] file, int maxSize = Sampler.DefaultSize) => Open(file, new MemoryStream(file), maxSize);

	public static Picture? Open(byte[] head, Stream file, int maxSize = Sampler.DefaultSize)
	{
		var rgba = new List<byte>();
		var width = 0;

		void Take(ReadOnlySpan<Rgba> row)
		{
			width = row.Length;
			foreach (var pixel in row)
				rgba.AddRange([pixel.Red, pixel.Green, pixel.Blue, pixel.Alpha]);
		}

		return DdsHeader.Parse(head) is { } header && Sampler.Read(header, file, Take, maxSize) ? new Picture(width, [.. rgba]) : null;
	}

	public static TextureFeatures? Features(byte[] file) =>
		DdsHeader.Parse(file) is { } header ? TextureFeatures.Of(header, new MemoryStream(file)) : null;

	public static string Pixels(byte[] file, int maxSize = Sampler.DefaultSize)
	{
		var image = Open(file, maxSize);
		Assert.NotNull(image);

		return Convert.ToHexStringLower([.. Enumerable.Range(0, image.PixelCount * 4).Select(at => image.Value(at / 4, at % 4))]);
	}

	private static byte[] Header(int width, int height, uint flags, string fourCc)
	{
		var header = new byte[128];
		"DDS "u8.CopyTo(header);
		Write(header, 4, 124);
		Write(header, 12, (uint)height);
		Write(header, 16, (uint)width);
		Write(header, 76, 32);
		Write(header, 80, flags);
		Encoding.ASCII.GetBytes(fourCc).CopyTo(header, 84);

		return header;
	}

	private static void Write(byte[] file, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(at), value);
}
