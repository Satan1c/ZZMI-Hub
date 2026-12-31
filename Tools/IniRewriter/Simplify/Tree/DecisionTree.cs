using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Tree;

internal static class DecisionTree
{
	public static Change? Rebuild(List<IniNode> nodes, int at, Conditions conditions, bool reorder)
	{
		if (BlockRun.From(nodes, at) is not { } run)
			return null;

		if (Smallest(run, conditions, reorder) is { } best)
			return Replace(nodes, run, best, conditions);

		return ValueChains.Join(nodes, run);
	}

	private static (RunModel Model, BuiltTree Built)? Smallest(BlockRun run, Conditions conditions, bool reorder)
	{
		var orders = reorder && DrawOrder.Grouped(run) is { } grouped ? new[] { run, grouped } : [run];
		(RunModel, BuiltTree)? best = null;

		foreach (var order in orders)
		{
			if (RunModel.Of(order, conditions) is not { } model || new Builder(model.Space, model.Items).Build() is not { } built)
				continue;

			if (best is null || built.Cost < best.Value.Item2.Cost)
				best = (model, built);
		}

		return best;
	}

	private static Change? Replace(List<IniNode> nodes, BlockRun run, (RunModel Model, BuiltTree Built) best, Conditions conditions)
	{
		var (model, built) = best;
		if (built.Cost >= RunModel.Lines(run) || !Check.Holds(built.Nodes, model.Space, model.Items))
			return null;

		var emitter = new Emitter(model.Space, model.Items, conditions);
		run.Replace(nodes, run.Blocks.Count, emitter.Emit(built.Nodes));

		return new Change(run.Blocks[0].Line, $"{Plural.Count(run.Blocks.Count, "`if` block", "`if` blocks")} into a tree of fewer lines");
	}
}
