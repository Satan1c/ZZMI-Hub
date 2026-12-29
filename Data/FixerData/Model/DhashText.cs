using System.Buffers;
using System.Globalization;

namespace ZZMI_Hub.Data.FixerData.Model;

public static class DhashText
{
	private const int MaxDigits = 16;
	private static readonly SearchValues<char> HexDigits = SearchValues.Create("0123456789abcdefABCDEF");

	public static bool TryParse(string? text, out ulong dhash)
	{
		dhash = 0;

		return text is { Length: > 0 and <= MaxDigits }
			&& !text.AsSpan().ContainsAnyExcept(HexDigits)
			&& ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out dhash);
	}

	public static string Of(ulong dhash) => dhash.ToString("x16", CultureInfo.InvariantCulture);
}
