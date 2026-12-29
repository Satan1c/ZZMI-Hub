using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Branches;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Tree;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify;

internal sealed class SectionSimplifier(Conditions conditions, bool reorder)
{
	public List<Change> Run(IniSection section)
	{
		var changes = new List<Change>();

		if (section.Kind == IniSectionKind.Key)
			KeyConditions(section, changes);
		else if (section.Kind.IsCommandList())
			Tree(section.Body, changes);

		return changes;
	}

	private void KeyConditions(IniSection section, List<Change> changes)
	{
		foreach (var entry in section.Body.OfType<IniEntry>().Where(e => e.Is("condition")))
			Respell(entry.ValueCode, entry.Line, text => entry.Value = text, changes);
	}

	private void Tree(List<IniNode> nodes, List<Change> changes)
	{
		do
		{
			if (reorder)
				changes.AddRange(DrawSort.Apply(nodes));

			foreach (var block in nodes.OfType<IniConditional>())
			{
				foreach (var branch in block.Branches)
					Tree(branch.Body, changes);

				BranchConditions(block, changes);
			}
		}
		while (Sweep(nodes, changes));
	}

	private void BranchConditions(IniConditional block, List<Change> changes)
	{
		foreach (var branch in block.Branches.Where(b => b.Condition is not null))
			Respell(branch.Condition!, branch.Line, text => branch.Condition = text, changes);
	}

	private void Respell(string condition, int line, Action<string> assign, List<Change> changes)
	{
		if (conditions.Normalise(condition) is not { } text || text == condition.Trim() || ClarityParentheses.Only(condition, text))
			return;

		changes.Add(new Change(line, $"the condition `{condition.Trim()}` to `{text}`", true));
		assign(text);
	}

	private bool Sweep(List<IniNode> nodes, List<Change> changes)
	{
		var changed = false;

		for (var at = 0; at < nodes.Count; at++)
		{
			while (at < nodes.Count && nodes[at] is IniConditional && RewriteAt(nodes, at) is { } change)
			{
				changes.Add(change);
				changed = true;
			}
		}

		return changed;
	}

	private Change? RewriteAt(List<IniNode> nodes, int at) =>
		ConstantBranches.Fold(nodes, at)
		?? EmptyBranches.Prune(nodes, at, conditions)
		?? CommonLines.Hoist(nodes, at, conditions)
		?? RepeatedConditions.Inline(nodes, at, conditions)
		?? RepeatedConditions.Merge(nodes, at, conditions)
		?? DecisionTree.Rebuild(nodes, at, conditions, reorder)
		?? ElseBranches.Close(nodes, at, conditions);
}
