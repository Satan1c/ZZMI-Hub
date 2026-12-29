using ZZMI_Hub.Core.Ini.Expressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

internal static class ValueChains
{
	public static Change? Join(List<IniNode> nodes, BlockRun run)
	{
		if (Test(run.Blocks[0]) is not { } head)
			return null;

		var count = Length(run.Blocks, head);
		if (count < 2)
			return null;

		run.Replace(nodes, count, [Chain(run.Blocks.Take(count))]);

		return new Change(run.Blocks[0].Line, $"{(count == 2 ? "two" : count)} `if {head.Variable} == ...` blocks in a row into one `if`/`elif` chain");
	}

	private static int Length(List<IniConditional> blocks, (string Variable, double Number) head)
	{
		var watched = new HashSet<string>([new VariableExpr(head.Variable).Name], StringComparer.OrdinalIgnoreCase);
		var numbers = new HashSet<double> { head.Number };
		var count = 1;

		while (count < blocks.Count && !BodyFacts.MayAssign(blocks[count - 1].Branches[0].Body, watched) && Test(blocks[count]) is { } next
			&& next.Variable.Equals(head.Variable, StringComparison.OrdinalIgnoreCase) && numbers.Add(next.Number))
			count++;

		return count;
	}

	private static IniConditional Chain(IEnumerable<IniConditional> blocks)
	{
		var chain = new IniConditional();

		foreach (var only in blocks.Select(b => b.Branches[0]))
		{
			var branch = new IniBranch(chain.Branches.Count == 0 ? BranchKind.If : BranchKind.ElseIf, only.Condition);
			branch.Body.AddRange(only.Body);
			chain.Branches.Add(branch);
		}

		return chain;
	}

	private static (string Variable, double Number)? Test(IniConditional block)
	{
		if (block.Branches is not [{ Condition: { } condition }] || ExprParser.Parse(condition) is not { } tree)
			return null;

		return ExprPrinter.Unwrap(tree) switch
		{
			BinaryExpr { Operator: "==", Left: VariableExpr v, Right: NumberExpr n } => (v.Text, n.Value),
			BinaryExpr { Operator: "==", Left: NumberExpr n, Right: VariableExpr v } => (v.Text, n.Value),
			_ => null,
		};
	}
}
