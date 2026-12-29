using ZZMI_Hub.Core.Ini.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

internal static class ConstantFolder
{
	public static double? Fold(ExprNode node) => node switch
	{
		NumberExpr number => Rounded(number.Value),
		ParenExpr paren => Fold(paren.Inner),
		UnaryExpr { Operator: "!" or "-" or "+" } unary when Fold(unary.Operand) is { } x => Rounded(ExprOperators.Unary[unary.Operator](x)),
		// XXMI truncates the operands of bitwise operators to 32-bit integers.
		BinaryExpr { Operator: not ("|" or "^" or "&" or "<<" or ">>") } binary => FoldBinary(binary),
		_ => null,
	};

	private static double? FoldBinary(BinaryExpr binary)
	{
		var left = Fold(binary.Left);
		var right = Fold(binary.Right);

		if (binary.Operator == "&&" && (left == 0 || right == 0))
			return 0;
		if (binary.Operator == "||" && (left is not null and not 0 || right is not null and not 0))
			return 1;

		return left is { } a && right is { } b ? Rounded(ExprOperators.Binary[binary.Operator](a, b)) : null;
	}

	private static double? Rounded(double value) => (double)(float)value is var rounded && double.IsFinite(rounded) ? rounded : null;
}
