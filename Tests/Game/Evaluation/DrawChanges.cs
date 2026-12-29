using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal static class DrawChanges
{
	public static List<string> Between(FileSet original, int? originalVersion, FileSet result)
	{
		var (before, after) = (ModSections.Read(original), ModSections.Read(result));
		var (oldGame, game) = (GameComponent.InVersion(originalVersion), GameComponent.InVersion(null));

		return
		[
			.. ModVariables.States(before, after)
				.SelectMany(state => Between(GameFrame.Of(before, oldGame, state), GameFrame.Of(after, game, state)))
				.Distinct()
				.Order(StringComparer.Ordinal),
		];
	}

	private static IEnumerable<string> Between(SortedDictionary<string, List<Draw>> before, SortedDictionary<string, List<Draw>> after) =>
		before.Keys.Union(after.Keys).SelectMany(part => Between(before.GetValueOrDefault(part), after.GetValueOrDefault(part)).Select(change => $"{part}: {change}"));

	private static IEnumerable<string> Between(List<Draw>? before, List<Draw>? after) => (before, after) switch
	{
		(not null, not null) => Changes(before, after),
		(null, not null) => Shown(after).Select(draw => $"new, {draw}"),
		_ => Shown(before!).Select(draw => $"gone, was {draw}"),
	};

	private static IEnumerable<string> Shown(List<Draw> draws) =>
		draws.Count == 0 ? ["hidden"] : draws.Where(d => !d.IsTheGames).Select(d => d.ToString());

	private static IEnumerable<string> Changes(List<Draw> before, List<Draw> after)
	{
		if (before.Count != after.Count)
			return [$"{before.Count} draws -> {after.Count}"];

		return before.Zip(after).SelectMany(draw => draw.First.Differences(draw.Second));
	}
}
