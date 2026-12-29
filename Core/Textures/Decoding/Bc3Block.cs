using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal readonly struct Bc3Block(Bc1Block colour) : IBlock<Bc3Block>
{
	private const int AlphaSize = 8;

	public static int Size => AlphaSize + Bc1Block.Size;

	public static Bc3Block Read(ReadOnlySpan<byte> block) => new(new Bc1Block(block[AlphaSize..], alwaysFourColours: true));

	public Rgba Pixel(int index) => colour.Pixel(index);
}
