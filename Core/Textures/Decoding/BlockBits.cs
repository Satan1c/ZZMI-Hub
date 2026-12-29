using System.Buffers.Binary;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal readonly struct BlockBits(ReadOnlySpan<byte> block)
{
	private readonly ulong _low = BinaryPrimitives.ReadUInt64LittleEndian(block);
	private readonly ulong _high = BinaryPrimitives.ReadUInt64LittleEndian(block[8..]);

	public int Read(int at, int count) => (int)(From(at) & ((1UL << count) - 1));

	private ulong From(int at) =>
		// A shift by 64 would do nothing, so the upper half is shifted in two steps.
		at < 64 ? _low >> at | _high << 1 << (63 - at) : _high >> (at - 64);
}
