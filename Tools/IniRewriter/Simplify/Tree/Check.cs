using ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Tree;

internal static class Check
{
	public static bool Holds(IReadOnlyList<TreeNode> tree, StateSpace space, IReadOnlyList<Item> items)
	{
		for (var cell = 0; cell < space.Count; cell++)
		{
			var actual = new List<Item>();
			Walk(tree, cell, space, items, actual);
			var expected = items.Where(item => item.Runs[cell]).ToList();

			if (!Same(expected, actual))
				return false;
		}

		return true;
	}

	private static bool Same(List<Item> expected, List<Item> actual) =>
		Classes(expected, skip: false).SequenceEqual(Classes(actual, skip: false)) && Classes(expected, skip: true).Order().SequenceEqual(Classes(actual, skip: true).Order());

	private static IEnumerable<int> Classes(List<Item> ran, bool skip) => ran.Where(item => item.Skip == skip).Select(item => item.Class);

	private static void Walk(IReadOnlyList<TreeNode> nodes, int cell, StateSpace space, IReadOnlyList<Item> items, List<Item> ran)
	{
		foreach (var node in nodes)
		{
			if (node is TreeLine line)
				ran.Add(items[line.Item]);
			else if (Branch((TreeChain)node, space.ValueIndex(cell, ((TreeChain)node).Variable)) is { } group)
				Walk(group.Body.Nodes, cell, space, items, ran);
		}
	}

	private static TreeGroup? Branch(TreeChain chain, int value)
	{
		var tested = chain.HasElse ? chain.Groups.Count - 1 : chain.Groups.Count;

		return chain.Groups.Take(tested).FirstOrDefault(g => (g.Mask >> value & 1) == 1) ?? (chain.HasElse ? chain.Groups[^1] : null);
	}
}
