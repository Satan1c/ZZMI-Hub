using ZZMI_Hub.Core.Ini.Expressions;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

internal sealed record RunModel(StateSpace Space, List<Item> Items)
{
	public static RunModel? Of(BlockRun run, Conditions conditions)
	{
		var trees = run.Blocks.Select(Trees).ToList();
		if (trees.Any(t => t is null))
			return null;

		var asked = trees.SelectMany(t => t!).OfType<ExprNode>();
		if (StateSpace.Of(asked, conditions.ValuesOf) is not { } space)
			return null;

		var names = space.Texts.Select(text => new VariableExpr(text).Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
		if (run.Blocks.Any(b => BodyFacts.MayAssign(b.Branches.SelectMany(branch => branch.Body), names)))
			return null;

		return RunItems.Of(run.Blocks, trees!, space) is { } items ? new RunModel(space, items) : null;
	}

	public static int Lines(BlockRun run) =>
		run.Blocks.Sum(b => b.Branches.Count + 1 + b.Branches.Sum(branch => branch.Body.Count(n => n is not IniBlank)));

	private static List<ExprNode?>? Trees(IniConditional block)
	{
		var trees = block.Branches.Select(b => b.Condition is null ? null : ExprParser.Parse(b.Condition)).ToList();

		return trees.Where((tree, k) => tree is null && block.Branches[k].Kind != BranchKind.Else).Any() ? null : trees;
	}
}
