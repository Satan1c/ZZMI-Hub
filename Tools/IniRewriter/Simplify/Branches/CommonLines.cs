using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Branches;

internal static class CommonLines
{
	public static Change? Hoist(List<IniNode> nodes, int at, Conditions conditions)
	{
		var block = (IniConditional)nodes[at];
		if (block.Branches.Count < 2 || block.Branches[^1].Kind != BranchKind.Else)
			return null;

		if (block.Branches.Any(b => BodyFacts.DeclaresLocal(b.Body)))
			return null;

		return Starting(nodes, at, block, conditions) ?? Ending(nodes, at, block);
	}

	private static Change? Starting(List<IniNode> nodes, int at, IniConditional block, Conditions conditions)
	{
		var keys = block.Branches.Where(b => b.Kind != BranchKind.Else).Select(b => conditions.Key(b.Condition)).ToList();
		if (keys.Any(key => key is null))
			return null;

		var reads = keys.SelectMany(key => Conditions.Reads(key!)).ToHashSet(StringComparer.OrdinalIgnoreCase);
		var runs = block.Branches.Select(b => Run(b.Body.SkipWhile(n => n is IniBlank))).ToList();
		if (TakeCommon(block, runs, line => !BodyFacts.IsLocal(line) && !BodyFacts.MayAssign([line], reads)) is not { } moved)
			return null;

		nodes.InsertRange(at, moved);

		foreach (var branch in block.Branches)
			branch.Body.RemoveRange(0, branch.Body.TakeWhile(n => n is IniBlank).Count());

		return new Change(block.Line, $"{Plural.Count(moved.Count, "line", "lines")} every branch starts with, moved above the `if` block");
	}

	private static Change? Ending(List<IniNode> nodes, int at, IniConditional block)
	{
		var runs = block.Branches.Select(b => Run(b.Body.AsEnumerable().Reverse().SkipWhile(n => n is IniBlank))).ToList();
		if (TakeCommon(block, runs, line => !BodyFacts.IsLocal(line)) is not { } moved)
			return null;

		nodes.InsertRange(at + 1, moved.AsEnumerable().Reverse());

		return new Change(block.Line, $"{Plural.Count(moved.Count, "line", "lines")} every branch ends with, moved below the `if` block");
	}

	private static List<IniEntry> Run(IEnumerable<IniNode> from) => [.. from.TakeWhile(n => n is IniEntry).Cast<IniEntry>()];

	private static List<IniEntry>? TakeCommon(IniConditional block, List<List<IniEntry>> runs, Func<IniEntry, bool> movable)
	{
		var length = CommonLength(runs, movable);
		return length == 0 ? null : Take(block, runs, length);
	}

	private static int CommonLength(List<List<IniEntry>> runs, Func<IniEntry, bool> movable)
	{
		var length = 0;

		while (runs.All(run => length < run.Count) && movable(runs[0][length]) && runs.All(run => BodyFacts.SameLine(run[length], runs[0][length])))
			length++;

		return length;
	}

	private static List<IniEntry> Take(IniConditional block, List<List<IniEntry>> runs, int length)
	{
		for (var i = 0; i < runs.Count; i++)
		{
			foreach (var line in runs[i].Take(length))
				block.Branches[i].Body.Remove(line);
		}

		return [.. runs[0].Take(length)];
	}
}
