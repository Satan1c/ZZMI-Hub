using System.Buffers.Binary;

namespace ZZMI_Hub.Core.Textures.Dds;

public sealed record DdsHeader(int Width, int Height, TextureFormat Format, bool IsSrgb, int DataOffset)
{
	private const int MagicSize = 4;
	private const int HeaderSize = 124;
	private const int Dx10Size = 20;

	private const int SizeAt = 4;
	private const int HeightAt = 12;
	private const int WidthAt = 16;
	private const int PixelFlagsAt = 80;
	private const int FourCcAt = 84;
	private const int BitCountAt = 88;
	private const int RedMaskAt = 92;
	private const int DxgiFormatAt = MagicSize + HeaderSize;

	private const uint FourCcFlag = 0x4;
	private const uint RgbFlag = 0x40;

	private const uint Dx10FourCc = 0x30315844;
	private const uint Dxt1FourCc = 0x31545844;
	private const uint Dxt5FourCc = 0x35545844;

	private const int ColourBitCount = 32;
	private const uint RgbaRedMask = 0xFF;

	public static DdsHeader? Parse(ReadOnlySpan<byte> file)
	{
		if (file.Length < MagicSize + HeaderSize || !file[..MagicSize].SequenceEqual("DDS "u8))
			return null;

		if (Read(file, SizeAt) != HeaderSize)
			return null;

		var flags = Read(file, PixelFlagsAt);
		var fourCc = Read(file, FourCcAt);
		var hasDx10 = (flags & FourCcFlag) != 0 && fourCc == Dx10FourCc;
		var dataOffset = MagicSize + HeaderSize + (hasDx10 ? Dx10Size : 0);
		if (file.Length < dataOffset)
			return null;

		var (format, srgb) = hasDx10 ? FromDxgi((int)Read(file, DxgiFormatAt)) : Legacy(file, flags, fourCc);

		return new DdsHeader((int)Read(file, WidthAt), (int)Read(file, HeightAt), format, srgb, dataOffset);
	}

	private static uint Read(ReadOnlySpan<byte> file, int at) => BinaryPrimitives.ReadUInt32LittleEndian(file[at..]);

	private static (TextureFormat, bool) FromDxgi(int dxgi) => dxgi switch
	{
		28 => (TextureFormat.Rgba8, false),
		29 => (TextureFormat.Rgba8, true),
		87 or 88 => (TextureFormat.Bgra8, false),
		91 or 93 => (TextureFormat.Bgra8, true),
		71 => (TextureFormat.Bc1, false),
		72 => (TextureFormat.Bc1, true),
		77 => (TextureFormat.Bc3, false),
		78 => (TextureFormat.Bc3, true),
		95 => (TextureFormat.Bc6H, false),
		98 => (TextureFormat.Bc7, false),
		99 => (TextureFormat.Bc7, true),
		_ => (TextureFormat.Unknown, false),
	};

	private static (TextureFormat, bool) Legacy(ReadOnlySpan<byte> file, uint flags, uint fourCc)
	{
		if ((flags & FourCcFlag) != 0)
			return (FromFourCc(fourCc), false);

		var is32BitColour = (flags & RgbFlag) != 0 && Read(file, BitCountAt) == ColourBitCount;
		if (!is32BitColour)
			return (TextureFormat.Unknown, false);

		return (Read(file, RedMaskAt) == RgbaRedMask ? TextureFormat.Rgba8 : TextureFormat.Bgra8, false);
	}

	private static TextureFormat FromFourCc(uint fourCc) => fourCc switch
	{
		Dxt1FourCc => TextureFormat.Bc1,
		Dxt5FourCc => TextureFormat.Bc3,
		_ => TextureFormat.Unknown,
	};
}
