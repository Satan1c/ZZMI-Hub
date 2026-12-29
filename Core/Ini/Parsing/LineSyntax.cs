using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Parsing;

internal static partial class LineSyntax
{
	public enum FlowKeyword
	{
		None,
		If,
		ElseIf,
		Else,
		EndIf,
	}

	public readonly record struct FlowLine(FlowKeyword Keyword, string Condition, string? Comment, bool ExactSpelling);

	[GeneratedRegex(@"^(?:else\s+if|elif)(?=[\s(!$~-]|$)(?<rest>.*)$", RegexOptions.IgnoreCase)]
	private static partial Regex ElseIfRegex();

	[GeneratedRegex(@"^if(?=[\s(!$~-])(?<rest>.*)$", RegexOptions.IgnoreCase)]
	private static partial Regex IfRegex();

	[GeneratedRegex(@"^(?<word>else|endif)\s*(?:;(?<comment>.*))?$", RegexOptions.IgnoreCase)]
	private static partial Regex ClosingRegex();

	public static bool TryHeader(string line, out string name, out string suffix, out bool closed)
	{
		name = suffix = "";
		closed = false;
		if (line.Length == 0 || line[0] != '[')
			return false;

		var end = line.IndexOf(']');
		closed = end >= 0;
		name = (closed ? line[1..end] : line[1..]).Trim(' ', '\t');
		suffix = closed ? line[(end + 1)..] : "";
		return true;
	}

	public static FlowLine Flow(string line)
	{
		var closing = ClosingRegex().Match(line);
		if (closing.Success)
		{
			var keyword = closing.Groups["word"].Value.Equals("else", StringComparison.OrdinalIgnoreCase) ? FlowKeyword.Else : FlowKeyword.EndIf;
			var comment = closing.Groups["comment"].Success ? closing.Groups["comment"].Value : null;
			return new FlowLine(keyword, "", comment, line.Equals(keyword == FlowKeyword.Else ? "else" : "endif", StringComparison.OrdinalIgnoreCase));
		}

		var elseIf = ElseIfRegex().Match(line);
		if (elseIf.Success)
			return Conditional(FlowKeyword.ElseIf, line, elseIf.Groups["rest"].Value, "elif ", "else if ");

		var opening = IfRegex().Match(line);
		return opening.Success
			? Conditional(FlowKeyword.If, line, opening.Groups["rest"].Value, "if ")
			: new FlowLine(FlowKeyword.None, "", null, true);
	}

	public static IniEntry Entry(string line, int number, SourceLine source)
	{
		var equals = line.IndexOf('=');
		var keyPart = (equals < 0 ? line : line[..equals]).Trim();
		var value = equals < 0 ? null : line[(equals + 1)..].Trim();

		var words = keyPart.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		var modifierCount = 0;
		while (modifierCount < words.Length - 1 && IsModifier(words[modifierCount]))
			modifierCount++;

		var modifiers = words[..modifierCount];
		var key = string.Join(' ', words[modifierCount..]);
		return new IniEntry(key, value, modifiers) { Line = number, Source = source };
	}

	private static FlowLine Conditional(FlowKeyword keyword, string line, string rest, params string[] exactPrefixes)
	{
		// XXMI reads a ; comment as part of the condition.
		var comment = rest.IndexOf(';');
		var condition = (comment < 0 ? rest : rest[..comment]).Trim();
		var exact = comment < 0 && exactPrefixes.Any(p => line.StartsWith(p, StringComparison.OrdinalIgnoreCase));

		return new FlowLine(keyword, condition, comment < 0 ? null : rest[(comment + 1)..], exact);
	}

	private static bool IsModifier(string word) =>
		IniEntry.KnownModifiers.Contains(word, StringComparer.OrdinalIgnoreCase);
}
