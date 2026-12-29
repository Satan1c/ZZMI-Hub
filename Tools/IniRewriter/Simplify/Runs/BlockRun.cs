using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

internal sealed record BlockRun(List<int> Indexes, List<IniConditional> Blocks)
{
	private const int MaxBlocks = 256;

	public static BlockRun? From(List<IniNode> nodes, int at)
	{
		if (nodes[at] is not IniConditional first || !Plain(first))
			return null;

		var run = new BlockRun([at], [first]);

		for (var next = at + 1; next < nodes.Count && run.Blocks.Count < MaxBlocks; next++)
		{
			if (nodes[next] is IniConditional block && Plain(block))
			{
				run.Indexes.Add(next);
				run.Blocks.Add(block);
			}
			else if (nodes[next] is not (IniBlank or IniComment))
				break;
		}

		return run;
	}

	public void Replace(List<IniNode> nodes, int count, IEnumerable<IniNode> tree)
	{
		var at = Indexes[0];
		var length = Indexes[count - 1] - at + 1;
		var comments = nodes.Skip(at).Take(length).OfType<IniComment>().ToList();

		nodes.RemoveRange(at, length);
		nodes.InsertRange(at, [.. comments, .. tree]);
	}

	private static bool Plain(IniConditional block) =>
		!BodyFacts.DeclaresLocal(block.Branches.SelectMany(b => b.Body)) && block.Branches.All(b => !b.Body.OfType<IniConditional>().Any());
}
