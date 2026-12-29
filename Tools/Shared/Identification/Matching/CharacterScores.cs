using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Identification.Matching;

public readonly record struct CharacterScore(int Unique, int Shared);

public sealed class CharacterScores
{
	private readonly Dictionary<string, CharacterScore> _scores;

	private CharacterScores(Dictionary<string, CharacterScore> scores) => _scores = scores;

	public bool HasUnique => _scores.Values.Any(s => s.Unique > 0);

	public IReadOnlyList<string> UniqueCharacters =>
		_scores.Where(s => s.Value.Unique > 0).Select(s => s.Key).Order(StringComparer.OrdinalIgnoreCase).ToList();

	public static CharacterScores Of(IEnumerable<IReadOnlyList<HashRef>> perHash)
	{
		var scores = new Dictionary<string, CharacterScore>(StringComparer.OrdinalIgnoreCase);
		foreach (var refs in perHash)
		{
			var characters = CharactersOf(refs);
			foreach (var name in characters)
			{
				var score = scores.GetValueOrDefault(name);
				scores[name] = characters.Count == 1 ? score with { Unique = score.Unique + 1 } : score with { Shared = score.Shared + 1 };
			}
		}

		return new CharacterScores(scores);
	}

	public static CharacterScores Sum(IEnumerable<CharacterScores> parts) =>
		new(parts.SelectMany(p => p._scores)
			.GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(g => g.Key, g => new CharacterScore(g.Sum(s => s.Value.Unique), g.Sum(s => s.Value.Shared)), StringComparer.OrdinalIgnoreCase));

	public string? Best(IEnumerable<string> characters) =>
		characters
			.OrderByDescending(c => _scores.GetValueOrDefault(c).Unique)
			.ThenByDescending(c => _scores.GetValueOrDefault(c).Shared)
			.ThenBy(c => c, StringComparer.OrdinalIgnoreCase)
			.FirstOrDefault();

	public List<HashRef> Credit(IReadOnlyList<HashRef> refs)
	{
		var credited = Best(CharactersOf(refs));
		return refs.Where(r => string.Equals(r.Character.Name, credited, StringComparison.OrdinalIgnoreCase)).ToList();
	}

	public List<HashRef> Tied(IReadOnlyList<HashRef> refs)
	{
		var best = Best(CharactersOf(refs)) is { } credited ? _scores.GetValueOrDefault(credited) : default;

		return refs.Where(r => _scores.GetValueOrDefault(r.Character.Name) == best).ToList();
	}

	private static List<string> CharactersOf(IReadOnlyList<HashRef> refs) =>
		refs.Select(r => r.Character.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}
