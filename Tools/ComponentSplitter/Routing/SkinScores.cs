namespace ZZMI_Hub.Tools.ComponentSplitter.Routing;

internal sealed class SkinScores(IReadOnlyList<(IReadOnlySet<string> Keys, VertexScores Scores)> bound)
{
	public IReadOnlyList<VertexScores> For(DrawState draw)
	{
		if (bound.Count == 0)
			return [VertexScores.None];

		var possible = OrAll(bound, b => !b.Keys.Any(key => draw.NotTaken.Contains(key) || draw.Taken.Any(taken => BranchKeys.ExcludeEachOther(key, taken))));
		var decided = draw.Taken.Where(c => possible.Any(b => b.Keys.Contains(c))).ToList();

		return OrAll(possible, b => decided.All(b.Keys.Contains)).Select(b => b.Scores).Distinct().ToList();
	}

	private static IReadOnlyList<T> OrAll<T>(IReadOnlyList<T> items, Func<T, bool> matches) =>
		items.Where(matches).ToList() is { Count: > 0 } matching ? matching : items;
}
