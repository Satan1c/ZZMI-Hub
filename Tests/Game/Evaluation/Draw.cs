namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed record Draw(string Command, SortedDictionary<string, string> Bound)
{
	public const string Untouched = "the game's";
	public const string OfTheGame = "the game's draw";

	public bool IsTheGames => Command == OfTheGame && Bound.Count == 0;

	public IEnumerable<string> Differences(Draw other)
	{
		if (Command != other.Command)
			yield return $"{Command} -> {other.Command}";

		foreach (var register in Bound.Keys.Union(other.Bound.Keys, StringComparer.OrdinalIgnoreCase))
		{
			var (before, after) = (Bound.GetValueOrDefault(register, Untouched), other.Bound.GetValueOrDefault(register, Untouched));
			if (before != after)
				yield return $"{register} {before} -> {after}";
		}
	}

	public override string ToString() => string.Join(", ", [Command, .. Bound.Select(b => $"{b.Key} {b.Value}")]);
}
