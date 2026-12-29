using System.Numerics;
using System.Runtime.CompilerServices;
using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal readonly struct Bc7Block : IBlock<Bc7Block>
{
	private const int AlphaChannel = 3;

	private readonly BlockBits _bits;
	private readonly Bc7Mode? _mode;
	private readonly int _partition;
	private readonly int _rotation;
	private readonly bool _swapsIndices;

	private readonly int _endpointsAt;

	private Bc7Block(ReadOnlySpan<byte> block)
	{
		var number = BitOperations.TrailingZeroCount(block[0]);
		if (number >= Bc7Mode.All.Length)
			return;

		_bits = new BlockBits(block);
		_mode = Bc7Mode.All[number];
		var at = number + 1;

		_partition = _bits.Read(at, _mode.PartitionBits);
		at += _mode.PartitionBits;

		_rotation = _bits.Read(at, _mode.RotationBits);
		at += _mode.RotationBits;

		_swapsIndices = _bits.Read(at, _mode.IndexSelectionBits) == 1;
		_endpointsAt = at + _mode.IndexSelectionBits;
	}

	public static int Size => 16;

	public static Bc7Block Read(ReadOnlySpan<byte> block) => new(block);

	public Rgba Pixel(int index)
	{
		if (_mode is null)
			return default;

		var subset = Bc7Partitions.SubsetOf(_mode.Subsets, _partition, index);
		var (colour, alpha) = Weights(_mode, index);
		var pBits = PBits(_mode, subset);
		var colourAt = _endpointsAt + subset * 2 * _mode.ColourBits;
		var channelBits = _mode.Endpoints * _mode.ColourBits;

		return Rotated(new Rgba(
			Channel(colourAt, _mode.ColourBits, pBits, colour),
			Channel(colourAt + channelBits, _mode.ColourBits, pBits, colour),
			Channel(colourAt + 2 * channelBits, _mode.ColourBits, pBits, colour),
			_mode.AlphaBits > 0 ? Channel(_endpointsAt + 3 * channelBits + subset * 2 * _mode.AlphaBits, _mode.AlphaBits, pBits, alpha) : byte.MaxValue));
	}

	private (int Colour, int Alpha) Weights(Bc7Mode mode, int index)
	{
		var first = IndexWeights.Read(_bits, _endpointsAt + mode.IndicesAt, mode.IndexBits, mode.Subsets, _partition, index);
		if (mode.SecondIndexBits == 0)
			return (first, first);

		var second = IndexWeights.Read(_bits, _endpointsAt + mode.SecondIndicesAt, mode.SecondIndexBits, 1, 0, index);

		return _swapsIndices ? (second, first) : (first, second);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private byte Channel(int at, int bits, (int Count, int From, int To) pBits, int weight)
	{
		var from = _bits.Read(at, bits) << pBits.Count | pBits.From;
		var to = _bits.Read(at + bits, bits) << pBits.Count | pBits.To;

		return (byte)IndexWeights.Mix(Widen(from, bits + pBits.Count), Widen(to, bits + pBits.Count), weight);
	}

	private (int Count, int From, int To) PBits(Bc7Mode mode, int subset)
	{
		if (mode.PBits == Bc7PBits.None)
			return default;

		var at = _endpointsAt + mode.PBitsAt;
		if (mode.PBits == Bc7PBits.PerEndpoint)
			return (1, _bits.Read(at + subset * 2, 1), _bits.Read(at + subset * 2 + 1, 1));

		var shared = _bits.Read(at + subset, 1);

		return (1, shared, shared);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Widen(int value, int bits) => value << (8 - bits) | value >> (2 * bits - 8);

	private Rgba Rotated(Rgba pixel) => _rotation switch
	{
		1 => pixel with { Red = pixel.Alpha, Alpha = pixel.Red },
		2 => pixel with { Green = pixel.Alpha, Alpha = pixel.Green },
		3 => pixel with { Blue = pixel.Alpha, Alpha = pixel.Blue },
		_ => pixel,
	};
}
