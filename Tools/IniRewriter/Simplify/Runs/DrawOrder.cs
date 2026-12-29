using ZZMI_Hub.Core.Ini.Expressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

internal static class DrawOrder
{
	public static BlockRun? Grouped(BlockRun run)
	{
		var blocks = new List<IniConditional>();
		var segment = new List<IniConditional>();

		foreach (var block in run.Blocks)
		{
			if (Variables(block) is not null && Movable(block))
			{
				segment.Add(block);
				continue;
			}

			blocks.AddRange(Together(segment));
			blocks.Add(block);
			segment.Clear();
		}

		blocks.AddRange(Together(segment));

		return blocks.SequenceEqual(run.Blocks) ? null : run with { Blocks = blocks };
	}

	private static IEnumerable<IniConditional> Together(List<IniConditional> segment) =>
		segment.GroupBy(b => Variables(b)!).SelectMany(group => group);

	private static bool Movable(IniConditional block) =>
		block.Branches.SelectMany(b => b.Body).All(n => n is IniBlank or IniComment || n is IniEntry { Modifiers.Count: 0 } entry && Harmless(entry));

	private static bool Harmless(IniEntry entry) =>
		entry.Key.StartsWith("draw", StringComparison.OrdinalIgnoreCase)
		|| entry.Is("handling")
		|| entry.Is("run") && entry.ValueCode.TrimStart().StartsWith("commandlist", StringComparison.OrdinalIgnoreCase);

	private static string? Variables(IniConditional block)
	{
		var names = new SortedSet<string>(StringComparer.Ordinal);

		foreach (var condition in block.Branches.Select(b => b.Condition).OfType<string>())
		{
			if (ExprParser.Parse(condition) is not { } tree)
				return null;

			names.UnionWith(ExprPrinter.Unwrap(tree).Nodes().OfType<VariableExpr>().Select(v => v.Name.ToLowerInvariant()));
		}

		return string.Join(',', names);
	}
}
