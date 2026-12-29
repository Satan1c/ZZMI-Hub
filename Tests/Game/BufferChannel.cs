using System.Buffers.Binary;
using System.Globalization;

namespace ZZMI_Hub.Tests.Game;

internal sealed record BufferChannel(int Size, bool IsFloat, bool IsSigned)
{
	private const int HalfSize = 2;

	public byte[] Write(string text)
	{
		var buffer = new byte[sizeof(long)];

		if (!IsFloat)
			BinaryPrimitives.WriteInt64LittleEndian(buffer, long.Parse(text, CultureInfo.InvariantCulture));
		else if (Size == HalfSize)
			BinaryPrimitives.WriteHalfLittleEndian(buffer, Half.Parse(text, CultureInfo.InvariantCulture));
		else
			BinaryPrimitives.WriteSingleLittleEndian(buffer, float.Parse(text, CultureInfo.InvariantCulture));

		return buffer[..Size];
	}

	public string Read(ReadOnlySpan<byte> value)
	{
		if (IsFloat)
			return Size == HalfSize
				? BinaryPrimitives.ReadHalfLittleEndian(value).ToString(CultureInfo.InvariantCulture)
				: BinaryPrimitives.ReadSingleLittleEndian(value).ToString(CultureInfo.InvariantCulture);

		var bytes = new byte[sizeof(long)];
		value.CopyTo(bytes);

		var unused = 8 * (sizeof(long) - Size);
		var number = BinaryPrimitives.ReadInt64LittleEndian(bytes) << unused;

		return (IsSigned ? number >> unused : (long)((ulong)number >> unused)).ToString(CultureInfo.InvariantCulture);
	}
}
