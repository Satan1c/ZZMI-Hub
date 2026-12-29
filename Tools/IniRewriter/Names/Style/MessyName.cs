using System.Text.RegularExpressions;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Style;

internal static partial class MessyName
{
	private const int MinDigits = 2;
	private const int ReadableLetters = 3;

	[GeneratedRegex("(?<![0-9a-f])(?:[0-9a-f]{8}|[0-9a-f]{16}|[0-9a-f]{32})(?![0-9a-f])|(?<![0-9A-F])(?:[0-9A-F]{8}|[0-9A-F]{16}|[0-9A-F]{32})(?![0-9A-F])")]
	private static partial Regex HashRun();

	[GeneratedRegex(@"^(?:Texture|VB|IB)[_.\- ]?\d[0-9a-fA-F]*$")]
	private static partial Regex Placeholder();

	public static bool IsMessy(string name, KnownHashes? known = null)
	{
		var core = name.TrimStart('_', '.', ' ');

		if (core.Any(c => c > 127) || Placeholder().IsMatch(core))
			return true;

		var rest = HashRun().Replace(core, match => IsHash(match.Value, known) ? "\0" : match.Value);

		return rest.Contains('\0') || rest.Count(char.IsAsciiLetter) < ReadableLetters;
	}

	public static bool HasHash(string text) => HashRun().Matches(text).Any(match => IsHash(match.Value));

	private static bool IsHash(string run, KnownHashes? known = null) =>
		run.Count(char.IsAsciiDigit) >= MinDigits && (run.Any(char.IsAsciiLetter) || known?.Contains(run) == true);
}
