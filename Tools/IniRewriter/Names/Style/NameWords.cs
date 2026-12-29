namespace ZZMI_Hub.Tools.IniRewriter.Names.Style;

internal sealed record NameWords(IReadOnlyList<string> Full, IReadOnlyList<string> Spaced, IReadOnlyList<string> Dotted)
{
	public const string Ib = "IB";

	public static NameWords Same(IEnumerable<string> words) => new([.. words], [.. words], [.. words]);

	public static NameWords Of(IEnumerable<string> character, IEnumerable<string> component, string? part, IEnumerable<string> role, IEnumerable<string>? spacedWording = null)
	{
		IReadOnlyList<string> characterWords = [.. character];
		IReadOnlyList<string> componentWords = [.. component];
		IReadOnlyList<string> roleWords = [.. role];
		IReadOnlyList<string> spacedWords = spacedWording is null ? roleWords : [.. spacedWording];
		IReadOnlyList<string> partWords = part is null ? [] : [part];

		IReadOnlyList<string> spacedRole = part is null ? spacedWords : [.. spacedWords.Where(w => w != Ib)];

		var dropCharacter = componentWords.Count > 0 && !componentWords.SequenceEqual(characterWords, StringComparer.OrdinalIgnoreCase);

		return new(
			[.. characterWords, .. componentWords, .. partWords, .. roleWords],
			[.. Attach([.. characterWords, .. componentWords], part), .. spacedRole],
			[.. Attach(dropCharacter ? componentWords : characterWords, part), .. spacedRole]);
	}

	private static IReadOnlyList<string> Attach(IReadOnlyList<string> words, string? part)
	{
		if (part is null)
			return words;

		return words.Count == 0 ? [part] : [.. words.Take(words.Count - 1), words[^1] + part];
	}
}
