using System.Numerics;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Tree;

internal sealed class Builder(StateSpace space, IReadOnlyList<Item> items, long budget = Builder.DefaultBudget)
{
	public const long DefaultBudget = 30_000_000;

	private readonly Dictionary<(string, int, int), BuiltTree> _ranges = [];
	private readonly Dictionary<(string, int, int), bool> _depends = [];
	private long _spent;

	public BuiltTree? Build()
	{
		try
		{
			return Range(Box.Full(space), 0, items.Count - 1);
		}
		catch (BudgetSpent)
		{
			return null;
		}
	}

	private BuiltTree Range(Box box, int from, int to)
	{
		if (_ranges.TryGetValue((box.Key, from, to), out var known))
			return known;

		var cells = box.Cells(space);
		Charge(space.Count + (long)cells.Length * (to - from + 1));
		var active = Enumerable.Range(from, to - from + 1).Where(k => items[k].RunsIn(cells)).ToList();

		return _ranges[(box.Key, from, to)] = Cover(box, cells, active);
	}

	private BuiltTree Cover(Box box, int[] cells, List<int> active)
	{
		var best = new BuiltTree?[active.Count + 1];
		best[0] = BuiltTree.Empty;

		for (var end = 1; end <= active.Count; end++)
		{
			for (var start = 0; start < end; start++)
			{
				if (Segment(box, cells, active[start], active[end - 1]) is not { } segment)
					continue;

				var candidate = best[start]!.Then(segment);
				if (best[end] is null || candidate.Cost < best[end]!.Cost)
					best[end] = candidate;
			}
		}

		return best[active.Count]!;
	}

	private BuiltTree? Segment(Box box, int[] cells, int first, int last)
	{
		if (first == last && items[first].Everywhere(cells))
			return new BuiltTree([new TreeLine(first, items[first].Class)], 1);

		BuiltTree? best = null;

		for (var v = 0; v < space.Domains.Length; v++)
		{
			if (box.Values(v).Count() < 2 || !Depends(box, cells, first, v) || !Depends(box, cells, last, v))
				continue;

			if (Chain(box, v, first, last) is { } chain && (best is null || chain.Cost < best.Cost))
				best = chain;
		}

		return best;
	}

	private bool Depends(Box box, int[] cells, int item, int variable)
	{
		if (_depends.TryGetValue((box.Key, item, variable), out var known))
			return known;

		Charge(cells.Length);
		var runs = items[item].Runs;
		var stride = space.Stride(variable);
		var values = box.Values(variable).ToList();

		var depends = cells.Any(cell => values.Any(v => runs[cell] != runs[cell + (v - space.ValueIndex(cell, variable)) * stride]));

		return _depends[(box.Key, item, variable)] = depends;
	}

	private BuiltTree? Chain(Box box, int variable, int first, int last)
	{
		var groups = Grouped(box, variable, first, last);

		if (groups.Count == 1)
			return groups[0].Body;

		var filled = groups.Where(g => g.Body.Nodes.Count > 0).OrderBy(g => g.Body.First).ToList();
		var hasElse = filled.Count == groups.Count;

		if (hasElse)
			ElseLast(filled);

		var cost = filled.Sum(g => g.Body.Cost + 1) + 1;

		return new BuiltTree([new TreeChain(variable, filled, hasElse)], cost);
	}

	private static void ElseLast(List<TreeGroup> groups)
	{
		var most = groups.Max(g => BitOperations.PopCount(g.Mask));
		var largest = groups.Last(g => BitOperations.PopCount(g.Mask) == most);

		groups.Remove(largest);
		groups.Add(largest);
	}

	private List<TreeGroup> Grouped(Box box, int variable, int first, int last)
	{
		var groups = new List<TreeGroup>();

		foreach (var value in box.Values(variable))
		{
			var body = Range(box.Fix(variable, value), first, last);
			var at = groups.FindIndex(g => g.Body.Key == body.Key);

			if (at < 0)
				groups.Add(new TreeGroup(1UL << value, body));
			else
				groups[at] = groups[at] with { Mask = groups[at].Mask | 1UL << value };
		}

		return groups;
	}

	private void Charge(long cells)
	{
		_spent += cells;
		if (_spent > budget)
			throw new BudgetSpent();
	}

	private sealed class BudgetSpent : Exception;
}
