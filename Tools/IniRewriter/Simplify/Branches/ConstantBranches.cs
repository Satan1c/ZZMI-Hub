using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Branches;

internal static class ConstantBranches
{
	public static Change? Fold(List<IniNode> nodes, int at)
	{
		var block = (IniConditional)nodes[at];
		var decided = block.Branches.FirstOrDefault(b => Conditions.Constant(b.Condition) is not null);
		if (decided is null || BodyFacts.DeclaresLocal(block.Branches.SelectMany(b => b.Body)))
			return null;

		var (kept, dropped) = Split(block);
		Replace(nodes, at, block, kept, BodyFacts.CommentsOf(dropped));

		return new Change(block.Line, $"the constant condition `{decided.Condition!.Trim()}` of an `if` block");
	}

	private static (List<IniBranch> Kept, List<IniBranch> Dropped) Split(IniConditional block)
	{
		var kept = new List<IniBranch>();
		var dropped = new List<IniBranch>();
		var ended = false;

		foreach (var branch in block.Branches)
		{
			var constant = branch.Kind == BranchKind.Else ? true : Conditions.Constant(branch.Condition);
			if (ended || constant == false)
			{
				dropped.Add(branch);
				continue;
			}

			kept.Add(constant == true ? Retarget(branch, BranchKind.Else) : branch);
			ended = constant == true;
		}

		if (kept.Count > 0 && kept[0].Kind == BranchKind.ElseIf)
			kept[0] = Retarget(kept[0], BranchKind.If);

		return (kept, dropped);
	}

	private static void Replace(List<IniNode> nodes, int at, IniConditional block, List<IniBranch> kept, List<IniNode> comments)
	{
		if (kept.Count == 0 || kept[0].Kind == BranchKind.Else)
		{
			nodes.RemoveAt(at);
			nodes.InsertRange(at, kept.Count == 0 ? comments : [.. comments, .. kept[0].Body]);
			return;
		}

		block.Branches.Clear();
		block.Branches.AddRange(kept);
		nodes.InsertRange(at, comments);
	}

	internal static IniBranch Retarget(IniBranch branch, BranchKind kind)
	{
		if (branch.Kind == kind)
			return branch;

		var copy = new IniBranch(kind, kind == BranchKind.Else ? null : branch.Condition) { Line = branch.Line, Source = branch.Source?.Rewritten() };
		copy.Body.AddRange(branch.Body);
		return copy;
	}
}
