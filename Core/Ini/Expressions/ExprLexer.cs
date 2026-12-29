using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Ini.Expressions;

public enum ExprTokenKind
{
	Number,
	Operand,
	Function,
	Operator,
	OpenParen,
	CloseParen,
}

public readonly record struct ExprToken(ExprTokenKind Kind, string Text);

public static partial class ExprLexer
{
	private static readonly string[] Operators =
	[
		"===", "!==",
		"<<", ">>", "==", "!=", "//", "<=", ">=", "&&", "||", "**",
		"!", "~", "&", "|", "^", "*", "/", "%", "+", "-", "<", ">",
	];

	[GeneratedRegex(@"^(?:0x[0-9a-f]+|0b[01]+|(?:\d+\.?\d*|\.\d+)(?:e[+-]?\d+)?)", RegexOptions.IgnoreCase)]
	private static partial Regex NumberRegex();

	[GeneratedRegex(@"^[@#$]?[vphdcg]s$", RegexOptions.IgnoreCase)]
	private static partial Regex ShaderStageRegex();

	public static IReadOnlyList<ExprToken>? Tokenize(string text)
	{
		var tokens = new List<ExprToken>();
		var position = 0;

		while (position < text.Length)
		{
			if (char.IsWhiteSpace(text[position]))
			{
				position++;
				continue;
			}

			var token = Next(text, position);
			if (token is null)
				return null;

			tokens.Add(token.Value);
			position += token.Value.Text.Length;
		}

		return tokens;
	}

	private static ExprToken? Next(string text, int start)
	{
		var rest = text.AsSpan(start);
		if (rest[0] == '(')
			return new ExprToken(ExprTokenKind.OpenParen, "(");
		if (rest[0] == ')')
			return new ExprToken(ExprTokenKind.CloseParen, ")");

		foreach (var op in Operators)
		{
			if (rest.StartsWith(op, StringComparison.Ordinal))
				return new ExprToken(ExprTokenKind.Operator, op);
		}

		var number = NumberRegex().Match(text, start, text.Length - start);
		if (number.Success && number.Index == start)
			return new ExprToken(ExprTokenKind.Number, number.Value);

		var length = OperandLength(text, start);
		if (length == 0)
			return null;

		var word = text.Substring(start, length);
		var isCall = start + length < text.Length && text[start + length] == '(';
		return new ExprToken(isCall && ExprOperators.Functions.ContainsKey(word) ? ExprTokenKind.Function : ExprTokenKind.Operand, word);
	}

	private static int OperandLength(string text, int start)
	{
		var i = start;
		if (i < text.Length && text[i] is '@' or '#' or '$')
			i++;

		if (i < text.Length && text[i] == '\\')
		{
			var close = text.IndexOf('\\', i + 1);
			if (close < 0)
				return 0;
			i = close + 1;
		}

		var nameStart = i;
		while (i < text.Length && IsNameChar(text, start, i))
			i++;

		if (i == nameStart && text[start] is not ('@' or '#'))
			return 0;

		return Suffixes(text, i) - start;
	}

	private static bool IsNameChar(string text, int start, int i) =>
		char.IsLetterOrDigit(text[i]) || text[i] is '_' or '.' or '\\' ||
		(text[i] == '-' && ShaderStageRegex().IsMatch(text[start..i]) && i + 1 < text.Length && char.IsLetter(text[i + 1]));

	private static int Suffixes(string text, int i)
	{
		while (Suffix(text, i) is { } next)
			i = next;

		return i;
	}

	private static int? Suffix(string text, int i) =>
		i >= text.Length ? null
		: text[i] == '[' ? Balanced(text, i, '[', ']')
		: string.CompareOrdinal(text, i, "->", 0, 2) == 0 ? Member(text, i + 2)
		: null;

	private static int? Member(string text, int i)
	{
		var start = i;
		while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_'))
			i++;

		if (i == start)
			return null;

		return i < text.Length && text[i] == '(' ? Balanced(text, i, '(', ')') : i;
	}

	private static int? Balanced(string text, int open, char opening, char closing)
	{
		var depth = 0;
		for (var i = open; i < text.Length; i++)
		{
			if (text[i] == opening)
				depth++;
			else if (text[i] == closing && --depth == 0)
				return i + 1;
		}

		return null;
	}
}
