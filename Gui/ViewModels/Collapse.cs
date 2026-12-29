namespace ZZMI_Hub.Gui.ViewModels;

public static class Collapse
{
	public static IReadOnlyList<TRow> Of<T, TRow>(
		IEnumerable<T> items, Func<T, T, bool> same, Func<IReadOnlyList<T>, TRow> row)
	{
		List<TRow> rows = [];
		List<T> run = [];
		foreach (var item in items)
		{
			if (run.Count > 0 && !same(run[0], item))
			{
				rows.Add(row(run));
				run = [];
			}

			run.Add(item);
		}

		if (run.Count > 0)
			rows.Add(row(run));

		return rows;
	}

	public static IReadOnlyList<int> Lines(IReadOnlyList<int> own, IReadOnlyList<int>? named, int line) =>
		own is { Count: > 0 } ? own
		: named is { Count: > 0 } ? named
		: line > 0 ? [line] : [];

	public static IReadOnlyList<int> Merged(IEnumerable<int> named, IEnumerable<int> singles) =>
		[.. named.Concat(singles.Where(l => l > 0)).Distinct().OrderBy(l => l)];

	public static string CountTip(IEnumerable<int> lines) => string.Join(", ", lines.Select(l => $"line {l}"));
}
