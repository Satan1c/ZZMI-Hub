using System.Buffers.Binary;
using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal readonly struct Bc1Block : IBlock<Bc1Block>
{
	private readonly ushort _low;
	private readonly ushort _high;
	private readonly uint _indices;
	private readonly bool _fourColours;

	public Bc1Block(ReadOnlySpan<byte> block, bool alwaysFourColours)
	{
		_low = BinaryPrimitives.ReadUInt16LittleEndian(block);
		_high = BinaryPrimitives.ReadUInt16LittleEndian(block[2..]);
		_indices = BinaryPrimitives.ReadUInt32LittleEndian(block[4..]);
		_fourColours = alwaysFourColours || _low > _high;
	}

	public static int Size => 8;

	public static Bc1Block Read(ReadOnlySpan<byte> block) => new(block, alwaysFourColours: false);

	public Rgba Pixel(int index) => (_indices >> (index * 2) & 3) switch
	{
		0 => Expand(_low),
		1 => Expand(_high),
		2 => _fourColours ? Mix(2, 1) : Mix(1, 1),
		_ => _fourColours ? Mix(1, 2) : default,
	};

	private Rgba Mix(int weightLow, int weightHigh)
	{
		var (low, high) = (Expand(_low), Expand(_high));
		byte Blend(byte a, byte b) => (byte)((a * weightLow + b * weightHigh) / (weightLow + weightHigh));

		return new Rgba(Blend(low.Red, high.Red), Blend(low.Green, high.Green), Blend(low.Blue, high.Blue), byte.MaxValue);
	}

	private static Rgba Expand(ushort colour) =>
		new(Widen(colour >> 11 & 31, 5), Widen(colour >> 5 & 63, 6), Widen(colour & 31, 5), byte.MaxValue);

	private static byte Widen(int value, int bits) => (byte)(value << (8 - bits) | value >> (2 * bits - 8));
}
