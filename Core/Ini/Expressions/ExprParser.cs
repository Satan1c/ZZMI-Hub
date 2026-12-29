using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Ini.Expressions;

public sealed partial class ExprParser
{
	private static readonly string[][] BinaryLevels =
	[
		["||"],
		["&&"],
		["|"],
		["^"],
		["&"],
		["==", "!=", "===", "!=="],
		["<", "<=", ">", ">="],
		["<<", ">>"],
		["+", "-"],
		["*", "/", "//", "%"],
		["**"],
	];

	private static readonly int ExponentLevel = BinaryLevels.Length - 1;
	public const int MaxNesting = 64;
	public const int MaxDepth = 500;

	private readonly IReadOnlyList<ExprToken> _tokens;
	private int _position;
	private int _nesting;

	private ExprParser(IReadOnlyList<ExprToken> tokens) => _tokens = tokens;

	[GeneratedRegex(@"^\$\\?[\w\\.]+$")]
	private static partial Regex PlainVariableRegex();

	public static int Precedence(string op) =>
		Array.FindIndex(BinaryLevels, level => level.Contains(op)) is var index and >= 0
			? index
			: throw new ArgumentException($"`{op}` is not a binary operator.", nameof(op));

	public static ExprNode? Parse(string text)
	{
		var tokens = ExprLexer.Tokenize(text);
		if (tokens is null || tokens.Count == 0)
			return null;

		var parser = new ExprParser(tokens);
		var node = parser.ParseLevel(0);
		return node is not null && parser._position == tokens.Count && node.Depth() <= MaxDepth ? node : null;
	}

	private ExprToken? Peek => _position < _tokens.Count ? _tokens[_position] : null;

	private ExprNode? ParseLevel(int level)
	{
		if (level == BinaryLevels.Length)
			return ParseUnary();

		var left = ParseLevel(level + 1);
		while (left is not null && Peek is { Kind: ExprTokenKind.Operator } op && BinaryLevels[level].Contains(op.Text))
		{
			_position++;

			var right = level == ExponentLevel ? Nested(() => ParseLevel(level)) : ParseLevel(level + 1);
			if (right is null)
				return null;

			left = new BinaryExpr(left, op.Text, right);
			if (level == ExponentLevel)
				break;
		}

		return left;
	}

	private ExprNode? Nested(Func<ExprNode?> parse)
	{
		if (_nesting == MaxNesting)
			return null;

		_nesting++;
		var node = parse();
		_nesting--;

		return node;
	}

	private ExprNode? ParseUnary()
	{
		if (Peek is { Kind: ExprTokenKind.Operator, Text: "!" or "~" or "-" or "+" } op)
		{
			_position++;
			var operand = Nested(ParseUnary);
			return operand is null ? null : new UnaryExpr(op.Text, operand);
		}

		if (Peek is { Kind: ExprTokenKind.Function } function)
		{
			_position++;
			return Peek is { Kind: ExprTokenKind.OpenParen } && ParsePrimary() is ParenExpr call
				? new FunctionExpr(function.Text, call.Inner)
				: null;
		}

		return ParsePrimary();
	}

	private ExprNode? ParsePrimary()
	{
		if (Peek is not { } token)
			return null;

		_position++;
		return token.Kind switch
		{
			ExprTokenKind.Number => NumberExpr.Read(token.Text),
			ExprTokenKind.Operand => Operand(token.Text),
			ExprTokenKind.OpenParen => ParseParenthesised(),
			_ => null,
		};
	}

	private static ExprNode Operand(string text)
	{
		if (PlainVariableRegex().IsMatch(text))
			return new VariableExpr(text);

		return text[0] is '$' or '@' or '#' || text.Contains('[') || text.Contains("->")
			? new OperandExpr(text)
			: new IdentifierExpr(text);
	}

	private ExprNode? ParseParenthesised()
	{
		var inner = Nested(() => ParseLevel(0));
		if (inner is null || Peek is not { Kind: ExprTokenKind.CloseParen })
			return null;

		_position++;
		return new ParenExpr(inner);
	}
}
