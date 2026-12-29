namespace ZZMI_Hub.Core.Ini.Expressions;

public static class ExprPrinter
{
	public static string Print(ExprNode node) => node switch
	{
		ParenExpr paren => Print(paren.Inner),
		NumberExpr number => number.Text,
		VariableExpr variable => variable.Text,
		IdentifierExpr identifier => identifier.Name,
		OperandExpr operand => operand.Text,
		FunctionExpr function => $"{function.Name}({Print(function.Argument)})",
		UnaryExpr unary => unary.Operator + Wrap(unary.Operand, Unwrap(unary.Operand) is BinaryExpr || RepeatsSign(unary)),
		_ => Binary((BinaryExpr)node),
	};

	public static ExprNode Unwrap(ExprNode node) => Unwrap(node, (_, _) => true);

	public static ExprNode Unwrap(ExprNode node, Func<ParenExpr, string?, bool> remove, string? parentOperator = null) => node switch
	{
		ParenExpr paren when remove(paren, parentOperator) => Unwrap(paren.Inner, remove),
		ParenExpr paren => paren with { Inner = Unwrap(paren.Inner, remove) },
		UnaryExpr unary => unary with { Operand = Unwrap(unary.Operand, remove) },
		BinaryExpr binary => binary with { Left = Unwrap(binary.Left, remove, binary.Operator), Right = Unwrap(binary.Right, remove, binary.Operator) },
		FunctionExpr function => function with { Argument = Unwrap(function.Argument, remove) },
		_ => node,
	};

	public static ExprNode Peel(ExprNode node) => node is ParenExpr paren ? Peel(paren.Inner) : node;

	private static string Binary(BinaryExpr binary)
	{
		var rightFirst = binary.Operator == "**";

		return $"{Operand(binary.Left, binary.Operator, rightFirst)} {binary.Operator} {Operand(binary.Right, binary.Operator, !rightFirst)}";
	}

	private static string Operand(ExprNode child, string parentOperator, bool sameLevelDoes)
	{
		var parenthesise = Peel(child) is BinaryExpr inner && NeedsParentheses(inner, parentOperator, sameLevelDoes, child is ParenExpr);

		return Wrap(child, parenthesise);
	}

	private static bool NeedsParentheses(BinaryExpr inner, string parentOperator, bool sameLevelDoes, bool authored)
	{
		var level = ExprParser.Precedence(parentOperator);
		var own = ExprParser.Precedence(inner.Operator);

		if (own < level || (own == level && sameLevelDoes))
			return true;

		return authored ? inner.Operator != parentOperator : ExprClarity.Applies(parentOperator, inner.Operator);
	}

	private static bool RepeatsSign(UnaryExpr unary) =>
		// XXMI has no -- or ++ operator, so a repeated sign needs parentheses, as in -(-$a).
		unary.Operator is "-" or "+" && Unwrap(unary.Operand) is UnaryExpr inner && inner.Operator == unary.Operator;

	private static string Wrap(ExprNode node, bool parenthesise) => parenthesise ? $"({Print(node)})" : Print(node);
}
