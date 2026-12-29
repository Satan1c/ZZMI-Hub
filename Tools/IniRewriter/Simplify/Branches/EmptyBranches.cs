using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Branches;

internal static class EmptyBranches
{
	public static Change? Prune(List<IniNode> nodes, int at, Conditions conditions)
	{
		var block = (IniConditional)nodes[at];

		if (block.Branches.All(b => !BodyFacts.HasContent(b.Body)))
			return Remove(nodes, at, block);

		if (block.Branches.Count > 1 && !BodyFacts.HasContent(block.Branches[^1].Body))
			return DropEmptyEnd(nodes, at, block);

		return DropRepeated(nodes, at, block, conditions);
	}

	private static Change Remove(List<IniNode> nodes, int at, IniConditional block)
	{
		nodes.RemoveAt(at);
		nodes.InsertRange(at, BodyFacts.CommentsOf(block.Branches));

		return new Change(block.Line, "an `if` block with nothing in it");
	}

	private static Change DropEmptyEnd(List<IniNode> nodes, int at, IniConditional block)
	{
		var start = block.Branches.Count;
		while (start > 1 && !BodyFacts.HasContent(block.Branches[start - 1].Body))
			start--;

		var dropped = block.Branches.Skip(start).ToList();
		block.Branches.RemoveRange(start, dropped.Count);
		nodes.InsertRange(at, BodyFacts.CommentsOf(dropped));

		return new Change(dropped[0].Line, Describe(dropped));
	}

	private static string Describe(List<IniBranch> dropped) => dropped switch
	{
		[{ Kind: BranchKind.Else }] => "an empty `else` branch",
		[_] => "an empty `elif` branch",
		_ => $"{dropped.Count} empty branches at the end of an `if` block",
	};

	private static Change? DropRepeated(List<IniNode> nodes, int at, IniConditional block, Conditions conditions)
	{
		var asked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var branch in block.Branches.Where(b => b.Kind != BranchKind.Else))
		{
			if (conditions.Key(branch.Condition) is not { } key || asked.Add(key) || BodyFacts.DeclaresLocal(branch.Body))
				continue;

			block.Branches.Remove(branch);
			nodes.InsertRange(at, BodyFacts.CommentsOf([branch]));

			return new Change(branch.Line, $"an `elif {key}` that repeats an earlier condition");
		}

		return null;
	}
}
