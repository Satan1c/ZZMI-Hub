using System.Buffers;
using System.Text;
using System.Text.Unicode;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Ini;

public static class IniEncoding
{
	private const char FirstHeldByte = '\uDC80';
	private const char LastHeldByte = '\uDCFF';
	private const int HeldByteBase = 0xDC00;
	private const int LongestRune = 4;

	public static string Decode(ReadOnlySpan<byte> bytes)
	{
		// XXMI reads UTF-16 as UTF-8 and finds nothing in the file.
		if (IsUtf16(bytes))
			throw new MessageException(MessageCode.IniInUtf16);

		if (Utf8.IsValid(bytes))
			return Encoding.UTF8.GetString(bytes);

		var text = new StringBuilder(bytes.Length);

		while (!bytes.IsEmpty)
		{
			if (Rune.DecodeFromUtf8(bytes, out var rune, out var length) == OperationStatus.Done)
				text.Append(rune);
			else
				Hold(bytes[..length], text);

			bytes = bytes[length..];
		}

		return text.ToString();
	}

	public static string DecodeUtf16(ReadOnlySpan<byte> bytes)
	{
		var encoding = bytes is [0xFF, ..] or [not 0, 0, ..] ? Encoding.Unicode : Encoding.BigEndianUnicode;

		return encoding.GetString(bytes.StartsWith(encoding.Preamble) ? bytes[encoding.Preamble.Length..] : bytes);
	}

	public static byte[] Encode(string text)
	{
		if (!HoldsBytes(text))
			return Encoding.UTF8.GetBytes(text);

		var bytes = new ArrayBufferWriter<byte>(text.Length);

		for (var rest = text.AsSpan(); !rest.IsEmpty;)
		{
			Rune.DecodeFromUtf16(rest, out var rune, out var length);

			if (rest[0] is >= FirstHeldByte and <= LastHeldByte)
				bytes.Write([(byte)(rest[0] - HeldByteBase)]);
			else
				bytes.Advance(rune.EncodeToUtf8(bytes.GetSpan(LongestRune)));

			rest = rest[length..];
		}

		return bytes.WrittenSpan.ToArray();
	}

	public static string AsLoaded(string text) => HoldsBytes(text) ? Encoding.UTF8.GetString(Encode(text)) : text;

	private static void Hold(ReadOnlySpan<byte> bytes, StringBuilder text)
	{
		// A byte that is not valid UTF-8 becomes a lone low surrogate, which valid text never contains.
		foreach (var value in bytes)
			text.Append((char)(HeldByteBase + value));
	}

	public static bool IsUtf16(ReadOnlySpan<byte> bytes) =>
		// An ini file starts with an ASCII character, so one of the first two bytes of UTF-16 text is zero.
		bytes is [0xFF, 0xFE, ..] or [0xFE, 0xFF, ..] or [0, not 0, ..] or [not 0, 0, ..];

	private static bool HoldsBytes(string text) => text.AsSpan().ContainsAnyInRange(FirstHeldByte, LastHeldByte);
}
