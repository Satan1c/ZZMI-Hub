using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Branches;

internal static class RepeatedConditions
{
	public static Change? Inline(List<IniNode> nodes, int at, Conditions conditions)
	{
		var block = (IniConditional)nodes[at];

		foreach (var branch in block.Branches.Where(b => b.Kind != BranchKind.Else))
		{
			var key = conditions.Key(branch.Condition);

			if (key is null || branch.Body.Where(n => n is not IniBlank).ToList() is not [IniConditional { Branches: [var only] } inner]
				|| !key.Equals(conditions.Key(only.Condition), StringComparison.OrdinalIgnoreCase)
				|| BodyFacts.DeclaresLocal(only.Body))
				continue;

			branch.Body.Clear();
			branch.Body.AddRange(only.Body);
			return new Change(inner.Line, $"an `if {key}` repeated inside a branch under the same condition");
		}

		return null;
	}

	public static Change? Merge(List<IniNode> nodes, int at, Conditions conditions)
	{
		if (nodes[at] is not IniConditional { Branches: [var first] } || conditions.Key(first.Condition) is not { } key || BodyFacts.DeclaresLocal(first.Body))
			return null;

		var reads = Conditions.Reads(key);
		var assigns = BodyFacts.MayAssign(first.Body, reads);
		var last = at;
		var merged = 1;
		int? firstLine = null;

		while (!assigns && Following(nodes, last, key, conditions) is var (next, later))
		{
			assigns = Absorb(first, nodes, last, next, later, reads);
			firstLine ??= later.Line;
			last = next;
			merged++;
		}

		if (merged == 1)
			return null;

		nodes.RemoveRange(at + 1, last - at);

		return new Change(firstLine!.Value, $"{(merged == 2 ? "two" : merged)} `if {key}` blocks in a row into one");
	}

	private static bool Absorb(IniBranch first, List<IniNode> nodes, int last, int next, IniConditional later, ISet<string> reads)
	{
		first.Body.AddRange(nodes.Skip(last + 1).Take(next - last - 1).OfType<IniComment>());
		first.Body.AddRange(later.Branches[0].Body);

		return BodyFacts.MayAssign(later.Branches[0].Body, reads);
	}

	private static (int Index, IniConditional Block)? Following(List<IniNode> nodes, int from, string key, Conditions conditions)
	{
		var next = from + 1;
		while (next < nodes.Count && nodes[next] is IniBlank or IniComment)
			next++;

		return next < nodes.Count
			&& nodes[next] is IniConditional { Branches: [var only] } block
			&& key.Equals(conditions.Key(only.Condition), StringComparison.OrdinalIgnoreCase)
			&& !BodyFacts.DeclaresLocal(only.Body)
			? (next, block)
			: null;
	}
}
