using System.Globalization;

namespace ZZMI_Hub.Core.Ini.Expressions;

public abstract record ExprNode
{
	public abstract double? Evaluate(IReadOnlyDictionary<string, double> variables);
}

public sealed record NumberExpr(string Text, double Value) : ExprNode
{
	public static NumberExpr? Read(string text) => ValueOf(text) is { } value ? new NumberExpr(text, value) : null;

	private static double? ValueOf(string text) => text.ToLowerInvariant() switch
	{
		var hex when hex.StartsWith("0x") => Bits(hex[2..], NumberStyles.AllowHexSpecifier),
		var bin when bin.StartsWith("0b") => Bits(bin[2..], NumberStyles.AllowBinarySpecifier),
		var dec => double.TryParse(dec, CultureInfo.InvariantCulture, out var value) ? value : null,
	};

	private static double? Bits(string digits, NumberStyles style) =>
		long.TryParse(digits, style, CultureInfo.InvariantCulture, out var value) ? value : null;

	public override double? Evaluate(IReadOnlyDictionary<string, double> variables) => Value;
}

public sealed record VariableExpr(string Text) : ExprNode
{
	public string Name => Text.TrimStart('$').Split('\\', StringSplitOptions.RemoveEmptyEntries)[^1];

	public override double? Evaluate(IReadOnlyDictionary<string, double> variables) =>
		variables.TryGetValue(Name, out var value) ? value : null;
}

public sealed record IdentifierExpr(string Name) : ExprNode
{
	public override double? Evaluate(IReadOnlyDictionary<string, double> variables) =>
		ExprOperators.Constants.TryGetValue(Name, out var value) ? value : null;
}

public sealed record OperandExpr(string Text) : ExprNode
{
	public override double? Evaluate(IReadOnlyDictionary<string, double> variables) => null;
}

public sealed record FunctionExpr(string Name, ExprNode Argument) : ExprNode
{
	public override double? Evaluate(IReadOnlyDictionary<string, double> variables) =>
		ExprOperators.Functions[Name] is { } function && Argument.Evaluate(variables) is { } x ? function(x) : null;
}

public sealed record UnaryExpr(string Operator, ExprNode Operand) : ExprNode
{
	public override double? Evaluate(IReadOnlyDictionary<string, double> variables) =>
		Operand.Evaluate(variables) is { } x ? ExprOperators.Unary[Operator](x) : null;
}

public sealed record BinaryExpr(ExprNode Left, string Operator, ExprNode Right) : ExprNode
{
	public override double? Evaluate(IReadOnlyDictionary<string, double> variables)
	{
		var left = Left.Evaluate(variables);
		var right = Right.Evaluate(variables);

		if (Operator == "&&" && (left == 0 || right == 0))
			return 0;
		if (Operator == "||" && (left is not null and not 0 || right is not null and not 0))
			return 1;

		return left is { } a && right is { } b ? ExprOperators.Binary[Operator](a, b) : null;
	}
}

public sealed record ParenExpr(ExprNode Inner) : ExprNode
{
	public override double? Evaluate(IReadOnlyDictionary<string, double> variables) => Inner.Evaluate(variables);
}
