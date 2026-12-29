using System.Collections.Frozen;
using ZZMI_Hub.Core.Ini.Expressions;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

internal sealed class Conditions(Func<string, bool> isToggle, Func<string, IReadOnlyList<double>?> valuesOf)
{
	private static readonly FrozenSet<string> Comparisons =
		new HashSet<string>(["<", "<=", ">", ">=", "==", "!=", "===", "!==", "&&", "||"]).ToFrozenSet(EqualityComparer<string>.Default);
	private static readonly HashSet<string> Stable = new(["DRAW_TYPE"], StringComparer.OrdinalIgnoreCase);

	public static Conditions Of(ModContext mod)
	{
		var documents = RelatedMods.Of(mod).Select(m => m.Ini).Union([mod.Ini]).ToList();
		var domain = new ToggleDomain(documents);
		var values = new ValueDomain(documents);
		var lost = new LostStates(documents);

		return new Conditions(
			name => !lost.Has(name) && domain.Holds(mod.Ini, name),
			name => lost.Has(name) ? null : values.Of(mod.Ini, name));
	}

	public string? Normalise(string? condition)
	{
		if (condition is null || ExprParser.Parse(condition) is not { } tree)
			return null;

		if (PowerOfUnary(tree))
			return null;

		var rewritten = Rewrite(tree);
		var text = ExprPrinter.Print(rewritten);

		return ExprParser.Parse(text) is { } again && ExprPrinter.Unwrap(again).Equals(ExprPrinter.Unwrap(rewritten)) ? text : null;
	}

	private static bool PowerOfUnary(ExprNode tree) =>
		// XXMI reads -2 ** 2 as (-2) ** 2, unlike most languages.
		tree.Nodes().OfType<BinaryExpr>().Any(b => b.Operator == "**" && (ExprPrinter.Unwrap(b.Left) is UnaryExpr || ExprPrinter.Unwrap(b.Right) is UnaryExpr));

	public IReadOnlyList<double>? ValuesOf(string name) => valuesOf(name);

	public string? Key(string? condition) =>
		Normalise(condition) is { } text && ExprPrinter.Unwrap(ExprParser.Parse(text)!) is var tree && tree.Nodes().All(IsStable)
			? Readable(ExprPrinter.Print(tree))
			: null;

	private static string? Readable(string key) => ExprParser.Parse(key) is null ? null : key;

	public static HashSet<string> Reads(string key) =>
		new(ExprParser.Parse(key)!.Nodes().OfType<VariableExpr>().Select(v => v.Name), StringComparer.OrdinalIgnoreCase);

	public static bool? Constant(string? condition)
	{
		if (condition is null || ExprParser.Parse(condition) is not { } tree)
			return null;

		return ConstantFolder.Fold(tree) is { } value ? value != 0 : null;
	}

	private static bool IsStable(ExprNode node) => node switch
	{
		OperandExpr => false,
		IdentifierExpr identifier => Stable.Contains(identifier.Name),
		FunctionExpr function => !function.Name.Equals("random", StringComparison.OrdinalIgnoreCase),
		_ => true,
	};

	private ExprNode Rewrite(ExprNode node) => node switch
	{
		ParenExpr paren => paren with { Inner = Rewrite(paren.Inner) },
		UnaryExpr unary => Negate(unary.Operator, Rewrite(unary.Operand)),
		BinaryExpr binary => Compare(binary with { Left = Rewrite(binary.Left), Right = Rewrite(binary.Right) }),
		FunctionExpr function => function with { Argument = Rewrite(function.Argument) },
		_ => node,
	};

	private ExprNode Negate(string op, ExprNode operand) => (op, ExprPrinter.Peel(operand)) switch
	{
		("!", UnaryExpr { Operator: "!" } inner) when IsBoolean(inner.Operand) => inner.Operand,
		("-", UnaryExpr { Operator: "-" } inner) => inner.Operand,
		_ => new UnaryExpr(op, operand),
	};

	private ExprNode Compare(BinaryExpr node)
	{
		var (variable, number) = Operands(node);
		if (variable is null)
			return node;

		var positive = ToggleTruth(node.Operator, variable, number!.Value) ?? NonNegativeTruth(node, variable, number.Value);

		return positive switch
		{
			true => variable,
			false => new UnaryExpr("!", variable),
			null => node,
		};
	}

	private bool? ToggleTruth(string op, VariableExpr variable, double number) =>
		op is "==" or "!=" && IsToggle(variable) && number is 0 or 1 ? (number == 1) == (op == "==") : null;

	private bool? NonNegativeTruth(BinaryExpr node, VariableExpr variable, double number)
	{
		var op = ExprPrinter.Peel(node.Left) is NumberExpr ? Mirror(node.Operator) : node.Operator;
		bool? truth = (op, number) switch
		{
			(">", 0) or ("!=", 0) or (">=", 1) => true,
			("==", 0) or ("<=", 0) or ("<", 1) => false,
			_ => null,
		};

		return truth is not null && IsNonNegative(variable) ? truth : null;
	}

	private static string Mirror(string op) => op switch
	{
		"<" => ">",
		">" => "<",
		"<=" => ">=",
		">=" => "<=",
		_ => op,
	};

	private bool IsNonNegative(VariableExpr variable) =>
		!variable.Text.Contains('\\') && valuesOf(variable.Name) is { } values && values.All(v => v >= 0 && v == Math.Floor(v));

	private static (VariableExpr?, NumberExpr?) Operands(BinaryExpr node) => (ExprPrinter.Peel(node.Left), ExprPrinter.Peel(node.Right)) switch
	{
		(VariableExpr v, NumberExpr n) => (v, n),
		(NumberExpr n, VariableExpr v) => (v, n),
		_ => (null, null),
	};

	private bool IsBoolean(ExprNode node) => ExprPrinter.Peel(node) switch
	{
		UnaryExpr { Operator: "!" } => true,
		BinaryExpr binary => Comparisons.Contains(binary.Operator),
		VariableExpr variable => IsToggle(variable),
		_ => false,
	};

	private bool IsToggle(VariableExpr variable) => !variable.Text.Contains('\\') && isToggle(variable.Name);
}
