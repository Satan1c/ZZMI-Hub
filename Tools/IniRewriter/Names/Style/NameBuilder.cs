using System.Text;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Style;

internal static class NameBuilder
{
	public static string Compose(string prefix, NameWords words, NameStyle style)
	{
		if (style == NameStyle.Joined)
			return prefix + string.Concat(words.Full);

		return prefix == KindPrefixes.Override
			? prefix + " " + string.Join(' ', words.Spaced)
			: prefix + "." + string.Join('.', words.Dotted);
	}

	public static IEnumerable<string> Words(string text)
	{
		var word = new StringBuilder();

		foreach (var c in text.Append(' '))
		{
			if (char.IsAsciiLetterOrDigit(c))
			{
				word.Append(word.Length == 0 ? char.ToUpperInvariant(c) : c);
				continue;
			}

			if (word.Length > 0)
				yield return word.ToString();

			word.Clear();
		}
	}
}
