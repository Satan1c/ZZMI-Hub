using ZZMI_Hub.Core.Textures.Decoding;

namespace ZZMI_Hub.Core.Textures.Dds;

public static class TextureLayout
{
	private const long MaxPixelBytes = 1L << 30;

	public static long? TopLevelEnd(DdsHeader header)
	{
		if (header.Width < 1 || header.Height < 1 || Of(header) is not { } level)
			return null;

		// Compared before the multiplication, because a hostile header could make the product overflow.
		return level.Count > MaxPixelBytes / level.UnitBytes ? long.MaxValue : header.DataOffset + level.Count * level.UnitBytes;
	}

	internal static (long Count, int UnitBytes)? Of(DdsHeader header)
	{
		var pixels = (long)header.Width * header.Height;
		var blocks = (long)BlocksAcross(header.Width) * BlocksAcross(header.Height);

		return header.Format switch
		{
			TextureFormat.Rgba8 or TextureFormat.Bgra8 => (pixels, 4),
			TextureFormat.Bc1 => (blocks, Bc1Block.Size),
			TextureFormat.Bc3 => (blocks, Bc3Block.Size),
			TextureFormat.Bc6H => (blocks, Bc6HBlock.Size),
			TextureFormat.Bc7 => (blocks, Bc7Block.Size),
			_ => null,
		};
	}

	internal static int BlocksAcross(int pixels) =>
		// (pixels + 3) / 4 would overflow for a width near int.MaxValue, which a damaged header can hold.
		(pixels - 1) / 4 + 1;
}
