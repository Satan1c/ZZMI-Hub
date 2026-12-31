using System.Globalization;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify;

internal static class DrawSort
{
	public static List<Change> Apply(List<IniNode> nodes)
	{
		var changes = new List<Change>();
		var run = new List<Group>();
		var comments = new List<IniNode>();

		foreach (var node in nodes.ToList())
		{
			if (node is IniComment)
			{
				comments.Add(node);
			}
			else if (Start(node) is { } start)
			{
				run.Add(new Group([.. comments, node], start));
				comments.Clear();
			}
			else
			{
				Flush(nodes, run, changes);
				comments.Clear();
			}
		}

		Flush(nodes, run, changes);

		return changes;
	}

	private static void Flush(List<IniNode> nodes, List<Group> run, List<Change> changes)
	{
		var sorted = run.OrderBy(g => g.Start).ToList();

		if (!sorted.SequenceEqual(run))
		{
			var at = nodes.IndexOf(run[0].Nodes[0]);
			nodes.RemoveRange(at, run.Sum(g => g.Nodes.Count));
			nodes.InsertRange(at, sorted.SelectMany(g => g.Nodes));
			changes.Add(new Change(run[0].Nodes[^1].Line, $"{run.Count} `DrawIndexed` lines, sorted by first index"));
		}

		run.Clear();
	}

	private static long? Start(IniNode node)
	{
		if (node is not IniEntry { Modifiers.Count: 0 } entry || !entry.Is("drawindexed") || entry.InlineCommentStart >= 0)
			return null;

		var parts = entry.ValueCode.Split(',', StringSplitOptions.TrimEntries);
		var numbers = parts.Select(p => long.TryParse(p, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n : (long?)null).ToList();

		return parts.Length == 3 && numbers.All(n => n is not null) ? numbers[1] : null;
	}

	private readonly record struct Group(List<IniNode> Nodes, long Start);
}
