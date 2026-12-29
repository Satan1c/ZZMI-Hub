using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

internal sealed class ByteSink
{
	private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	private readonly List<byte> _bytes = [];

	public int Length => _bytes.Count;

	public void Byte(byte value) => _bytes.Add(value);

	public void Number(long value)
	{
		if (value < 0)
			throw Unstorable.Because("negative number", value);

		Raw((ulong)value);
	}

	public void Signed(long value) => Raw((ulong)((value << 1) ^ (value >> 63)));

	public void Text(string text)
	{
		var bytes = Encode(text);
		Number(bytes.Length);
		_bytes.AddRange(bytes);
	}

	public void Hash(string? hash)
	{
		if (!uint.TryParse(hash, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value) || hash != value.ToString("x8", CultureInfo.InvariantCulture))
			throw Unstorable.Because("hash", hash);

		Span<byte> bytes = stackalloc byte[sizeof(uint)];
		BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
		_bytes.AddRange(bytes);
	}

	public void Dhash(ulong dhash)
	{
		Span<byte> bytes = stackalloc byte[sizeof(ulong)];
		BinaryPrimitives.WriteUInt64LittleEndian(bytes, dhash);
		_bytes.AddRange(bytes);
	}

	public void Float(float value)
	{
		if (!float.IsFinite(value))
			throw Unstorable.Because("number", value);

		Span<byte> bytes = stackalloc byte[sizeof(float)];
		BinaryPrimitives.WriteSingleLittleEndian(bytes, value);
		_bytes.AddRange(bytes);
	}

	public void Append(ByteSink other) => _bytes.AddRange(other._bytes);

	public byte[] ToArray() => _bytes.ToArray();

	private static byte[] Encode(string text)
	{
		try
		{
			return Strict.GetBytes(text);
		}
		catch (EncoderFallbackException)
		{
			throw Unstorable.Because("text", text);
		}
	}

	private void Raw(ulong value)
	{
		for (; value >= 0x80; value >>= 7)
			Byte((byte)(value | 0x80));

		Byte((byte)value);
	}
}
