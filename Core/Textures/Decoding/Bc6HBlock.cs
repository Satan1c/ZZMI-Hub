using System.Runtime.CompilerServices;
using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal readonly struct Bc6HBlock : IBlock<Bc6HBlock>
{
	private const int PartitionBits = 5;
	private const int Points = 4;

	private readonly BlockBits _bits;
	private readonly Bc6HMode? _mode;
	private readonly Endpoints _endpoints;
	private readonly int _partition;
	private readonly int _indicesAt;

	private Bc6HBlock(ReadOnlySpan<byte> block)
	{
		_bits = new BlockBits(block);

		var at = ReadMode(_bits, out _mode);
		if (_mode is null)
			return;

		Span<int> endpoints = _endpoints;
		at = ReadEndpoints(_bits, at, _mode, endpoints);
		Reconstruct(endpoints, _mode);

		var partitionBits = _mode.Subsets == 2 ? PartitionBits : 0;
		_partition = _bits.Read(at, partitionBits);
		_indicesAt = at + partitionBits;
	}

	public static int Size => 16;

	public static Bc6HBlock Read(ReadOnlySpan<byte> block) => new(block);

	public Rgba Pixel(int index)
	{
		if (_mode is null)
			return new Rgba(0, 0, 0, byte.MaxValue);

		var weight = IndexWeights.Read(_bits, _indicesAt, _mode.IndexBits, _mode.Subsets, _partition, index);
		var subset = Bc7Partitions.SubsetOf(_mode.Subsets, _partition, index);

		return new Rgba(Channel(0, subset, weight), Channel(1, subset, weight), Channel(2, subset, weight), byte.MaxValue);
	}

	private byte Channel(int channel, int subset, int weight)
	{
		var start = channel * Points + subset * 2;

		return ToByte(Finish(IndexWeights.Mix(_endpoints[start], _endpoints[start + 1], weight)));
	}

	private static int ReadMode(BlockBits bits, out Bc6HMode? mode)
	{
		var code = bits.Read(0, 2);
		var isLong = code > 1;
		if (isLong)
			code = bits.Read(0, 5);

		mode = Bc6HMode.ByCode.GetValueOrDefault(code);

		return isLong ? 5 : 2;
	}

	private static int ReadEndpoints(BlockBits bits, int at, Bc6HMode mode, Span<int> endpoints)
	{
		foreach (var field in mode.Fields)
		{
			ref var endpoint = ref endpoints[field.Channel * Points + field.Point];
			endpoint |= field.Step > 0 ? bits.Read(at, field.Length) << field.First : Reversed(bits, at, field);
			at += field.Length;
		}

		return at;
	}

	private static int Reversed(BlockBits bits, int at, Bc6HField field)
	{
		var value = 0;
		for (var i = 0; i < field.Length; i++)
			value |= bits.Read(at + i, 1) << (field.First - i);

		return value;
	}

	private static void Reconstruct(Span<int> endpoints, Bc6HMode mode)
	{
		for (var channel = 0; channel < 3; channel++)
		{
			var values = endpoints.Slice(channel * Points, Points);

			for (var point = 1; point < mode.Subsets * 2 && mode.DeltaBits is not null; point++)
				values[point] = (SignExtend(values[point], mode.DeltaBits[channel]) + values[0]) & ((1 << mode.EndpointBits) - 1);

			for (var point = 0; point < mode.Subsets * 2; point++)
				values[point] = Unquantize(values[point], mode.EndpointBits);
		}
	}

	private static int SignExtend(int value, int bits) => value << (32 - bits) >> (32 - bits);

	private static int Unquantize(int value, int bits)
	{
		if (bits >= 15)
			return value;

		if (value == 0)
			return 0;

		return value == (1 << bits) - 1 ? 0xFFFF : ((value << 16) + 0x8000) >> bits;
	}

	private static ushort Finish(int value) => (ushort)(value * 31 >> 6);

	private static byte ToByte(ushort halfBits)
	{
		var value = (float)BitConverter.UInt16BitsToHalf(halfBits);

		return (byte)Math.Round(Math.Clamp(value, 0f, 1f) * 255);
	}

	[InlineArray(3 * Points)]
	private struct Endpoints
	{
		private int _first;
	}
}
