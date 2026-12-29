using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ZZMI_Hub.Core.Buffers.Formats;

internal static class ElementCopy
{
	private const uint SingleSign = 0x8000_0000;
	private const uint SingleInfinity = 0x7F80_0000;
	private const uint SingleQuiet = 0x0040_0000;
	private const ushort HalfSign = 0x8000;
	private const ushort HalfInfinity = 0x7C00;
	private const ushort HalfQuiet = 0x0200;

	public static void Column(ReadOnlySpan<byte> source, int sourceStride, Span<byte> destination, int destinationStride, ElementFormat format, int count)
	{
		var size = format.ByteSize;
		for (var (i, from, to) = (0, 0, 0); i < count; i++, from += sourceStride, to += destinationStride)
		{
			var element = destination.Slice(to, size);
			source.Slice(from, size).CopyTo(element);
			Settle(element, format);
		}
	}

	private static void Settle(Span<byte> element, ElementFormat format)
	{
		// ElementCodec makes every NaN a quiet one, and of the two SNORM values for -1 it writes only one.
		switch (format.Type, format.BitsPerComponent)
		{
			case (ComponentType.Float, 32):
				foreach (ref var bits in MemoryMarshal.Cast<byte, uint>(element))
					bits |= (bits & ~SingleSign) > SingleInfinity ? SingleQuiet : 0;
				break;
			case (ComponentType.Float, 16):
				foreach (ref var bits in MemoryMarshal.Cast<byte, ushort>(element))
					bits |= (bits & ~HalfSign) > HalfInfinity ? HalfQuiet : (ushort)0;
				break;
			case (ComponentType.SNorm, 8):
				foreach (ref var value in MemoryMarshal.Cast<byte, sbyte>(element))
					value = Math.Max(value, (sbyte)-sbyte.MaxValue);
				break;
			case (ComponentType.SNorm, 16):
				foreach (ref var value in MemoryMarshal.Cast<byte, short>(element))
					value = Math.Max(value, (short)-short.MaxValue);
				break;
		}
	}
}
