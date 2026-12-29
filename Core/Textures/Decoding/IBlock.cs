using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal interface IBlock<TSelf> where TSelf : struct, IBlock<TSelf>
{
	static abstract int Size { get; }

	static abstract TSelf Read(ReadOnlySpan<byte> block);

	Rgba Pixel(int index);
}
