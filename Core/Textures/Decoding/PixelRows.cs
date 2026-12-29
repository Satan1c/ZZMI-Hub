using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal abstract class PixelRows
{
	public abstract int MostRows { get; }

	public abstract int Read(int first, Span<Rgba> pixels);

	public static PixelRows? Create(DdsHeader header, Stream file, SampleGrid grid) => header.Format switch
	{
		TextureFormat.Rgba8 => new RawRows(header, file, grid, isBgra: false),
		TextureFormat.Bgra8 => new RawRows(header, file, grid, isBgra: true),
		TextureFormat.Bc1 => new BlockRows<Bc1Block>(header, file, grid),
		TextureFormat.Bc3 => new BlockRows<Bc3Block>(header, file, grid),
		TextureFormat.Bc6H => new BlockRows<Bc6HBlock>(header, file, grid),
		TextureFormat.Bc7 => new BlockRows<Bc7Block>(header, file, grid),
		_ => null,
	};
}
