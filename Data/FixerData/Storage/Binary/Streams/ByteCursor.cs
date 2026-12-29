using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

internal sealed class ByteCursor(byte[] data, int start, int end)
{
	private int _position = start;

	public int Remaining => end - _position;

	public byte Byte() => _position < end ? data[_position++] : throw Corrupt("The fixer data ends early.");

	public long Number()
	{
		var value = Raw();
		return value <= long.MaxValue ? (long)value : throw Corrupt("A number in the fixer data is out of range.");
	}

	public int Count() => Narrow(Number());

	public long Signed()
	{
		var value = Raw();
		return (long)(value >> 1) ^ -(long)(value & 1);
	}

	public string Text()
	{
		var bytes = Take(Count());
		return Encoding.UTF8.GetString(data, bytes._position, bytes.Remaining);
	}

	public string Hash()
	{
		var bytes = Take(sizeof(uint));
		return BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(bytes._position, sizeof(uint))).ToString("x8", CultureInfo.InvariantCulture);
	}

	public ulong Dhash()
	{
		var bytes = Take(sizeof(ulong));
		return BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(bytes._position, sizeof(ulong)));
	}

	public float Float()
	{
		var bytes = Take(sizeof(float));
		var value = BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(bytes._position, sizeof(float)));

		return float.IsFinite(value) ? value : throw Corrupt("A number in the fixer data is out of range.");
	}

	public ByteCursor Take(int length)
	{
		if (length > Remaining)
			throw Corrupt("The fixer data ends early.");

		var slice = new ByteCursor(data, _position, _position + length);
		_position += length;
		return slice;
	}

	public static int Narrow(long value) => value is >= int.MinValue and <= int.MaxValue ? (int)value : throw Corrupt("A number in the fixer data is out of range.");

	public static InvalidDataException Corrupt(string reason) => new(reason);

	private ulong Raw()
	{
		ulong value = 0;
		for (var shift = 0; shift <= 63; shift += 7)
		{
			var next = Byte();
			value |= (ulong)(next & 0x7F) << shift;
			if (next < 0x80)
				return value;
		}

		throw Corrupt("A number in the fixer data is too long.");
	}
}
