using ZZMI_Hub.Core.Ini.Expressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

internal sealed record Item(IniNode Node, int Class, bool Skip, bool[] Runs)
{
	public bool RunsIn(int[] cells) => cells.Any(cell => Runs[cell]);

	public bool Everywhere(int[] cells) => cells.All(cell => Runs[cell]);
}

internal static class RunItems
{
	public static List<Item>? Of(IReadOnlyList<IniConditional> blocks, IReadOnlyList<List<ExprNode?>> conditions, StateSpace space)
	{
		var items = new List<Item>();
		var cells = Enumerable.Range(0, space.Count).Select(space.Values).ToList();
		var classes = new Dictionary<string, int>();

		for (var b = 0; b < blocks.Count; b++)
		{
			if (Taken(conditions[b], cells) is not { } taken)
				return null;

			for (var k = 0; k < blocks[b].Branches.Count; k++)
			{
				var runs = taken.Select(branch => branch == k).ToArray();
				items.AddRange(blocks[b].Branches[k].Body.Where(n => n is not IniBlank).Select(n => new Item(n, ClassOf(n, classes), IsSkip(n), runs)));
			}
		}

		return items;
	}

	private static int[]? Taken(List<ExprNode?> branches, List<Dictionary<string, double>> cells)
	{
		var taken = new int[cells.Count];

		for (var cell = 0; cell < cells.Count; cell++)
		{
			var values = cells[cell];
			taken[cell] = -1;

			for (var k = 0; k < branches.Count && taken[cell] < 0; k++)
			{
				if (branches[k] is null)
					taken[cell] = k;
				else if (branches[k]!.IsTrue(values) is not { } holds)
					return null;
				else if (holds)
					taken[cell] = k;
			}
		}

		return taken;
	}

	private static int ClassOf(IniNode node, Dictionary<string, int> classes)
	{
		var text = node is IniEntry entry
			? $"{string.Join(' ', entry.Modifiers)} {entry.Key} = {entry.ValueCode.Trim()}".ToLowerInvariant()
			: node.ToString()!;

		return classes.TryGetValue(text, out var known) ? known : classes[text] = classes.Count;
	}

	private static bool IsSkip(IniNode node) =>
		node is IniEntry entry && entry.Is("handling") && entry.ValueCode.Trim().Equals("skip", StringComparison.OrdinalIgnoreCase);
}
