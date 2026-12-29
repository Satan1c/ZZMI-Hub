using ZZMI_Hub.Core.Ini.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

internal static class ClarityParentheses
{
	public static bool Only(string condition, string text) =>
		WithoutParentheses(condition) == WithoutParentheses(text)
		&& ExprParser.Parse(condition) is { } before && ExprParser.Parse(text) is { } after
		&& Strip(before).Equals(Strip(after));

	private static string WithoutParentheses(string text) => text.Trim().Replace("(", "").Replace(")", "");

	private static ExprNode Strip(ExprNode node) => ExprPrinter.Unwrap(node, IsClarity);

	private static bool IsClarity(ParenExpr paren, string? parentOperator) =>
		parentOperator is not null && paren.Inner is BinaryExpr inner && ExprClarity.Applies(parentOperator, inner.Operator);
}
