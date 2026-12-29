using ZZMI_Hub.Core.Ini.Expressions;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Branches;

internal static class ElseBranches
{
	public static Change? Close(List<IniNode> nodes, int at, Conditions conditions)
	{
		var block = (IniConditional)nodes[at];
		var closed = ClosesWithElse(block, conditions);

		if (closed)
		{
			var last = block.Branches[^1];
			block.Branches[^1] = ConstantBranches.Retarget(last, BranchKind.Else);
		}

		var turned = TurnsRound(block, conditions);

		if (!closed && !turned)
			return null;

		return new Change(block.Line, turned ? "an `if` chain on a toggle into `if $x`/`else`" : "the last `elif` of a chain into `else`");
	}

	private static bool ClosesWithElse(IniConditional block, Conditions conditions)
	{
		var branches = block.Branches;
		if (branches.Count < 2 || branches[^1].Kind != BranchKind.ElseIf || Tests(branches) is not { } tests)
			return false;

		var variable = tests[0].Variable;
		if (conditions.ValuesOf(variable) is not { } values)
			return false;

		var earlier = tests.SkipLast(1).ToList();
		return values.Where(v => !earlier.Any(t => t.Holds(v))).All(tests[^1].Holds);
	}

	private static bool TurnsRound(IniConditional block, Conditions conditions)
	{
		if (block.Branches is not [{ Kind: BranchKind.If } first, { Kind: BranchKind.Else } second] || Negated(first.Condition) is not { } variable)
			return false;

		if (BodyFacts.DeclaresLocal(first.Body.Concat(second.Body)) || !IsToggle(conditions.ValuesOf(variable)))
			return false;

		var then = first.Body.ToList();
		first.Body.Clear();
		first.Body.AddRange(second.Body);
		second.Body.Clear();
		second.Body.AddRange(then);
		first.Condition = "$" + variable;

		return true;
	}

	private static bool IsToggle(IReadOnlyList<double>? values) => values is [0, 1];

	private static List<(string Variable, Func<double, bool> Holds)>? Tests(List<IniBranch> branches)
	{
		var tests = new List<(string, Func<double, bool>)>();

		foreach (var branch in branches)
		{
			if (Test(branch.Condition) is not { } test || tests.Count > 0 && !test.Variable.Equals(tests[0].Item1, StringComparison.OrdinalIgnoreCase))
				return null;

			tests.Add(test);
		}

		return tests;
	}

	private static (string Variable, Func<double, bool> Holds)? Test(string? condition)
	{
		if (condition is null || ExprParser.Parse(condition) is not { } tree)
			return null;

		return ExprPrinter.Unwrap(tree) switch
		{
			VariableExpr v when Plain(v) => (v.Name, x => x != 0),
			UnaryExpr { Operator: "!", Operand: var operand } when ExprPrinter.Unwrap(operand) is VariableExpr v && Plain(v) => (v.Name, x => x == 0),
			BinaryExpr { Operator: "==" or "!=" } b when Compared(b) is var (v, n) && v is not null && Plain(v) => (v.Name, EqualTo(n, b.Operator == "==")),
			_ => null,
		};
	}

	private static Func<double, bool> EqualTo(double number, bool equal) => x => (x == number) == equal;

	private static (VariableExpr?, double) Compared(BinaryExpr node) => (node.Left, node.Right) switch
	{
		(VariableExpr v, NumberExpr n) => (v, n.Value),
		(NumberExpr n, VariableExpr v) => (v, n.Value),
		_ => (null, 0),
	};

	private static string? Negated(string? condition) =>
		condition is not null && ExprParser.Parse(condition) is { } tree
			&& ExprPrinter.Unwrap(tree) is UnaryExpr { Operator: "!", Operand: var operand }
			&& ExprPrinter.Unwrap(operand) is VariableExpr v && Plain(v) ? v.Name : null;

	private static bool Plain(VariableExpr variable) => !variable.Text.Contains('\\');
}
