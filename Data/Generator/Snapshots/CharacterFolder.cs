using ZZMI_Hub.Data.Generator.Git;

namespace ZZMI_Hub.Data.Generator.Snapshots;

public sealed record CharacterFolder(string Category, string Name)
{
	public IReadOnlyList<string> Spellings { get; init; } = [Name];

	public string Path => Under(Name);

	public IEnumerable<string> Paths => Spellings.Select(Under);

	public string PathAt(GitRepository git, string commit) =>
		Spellings.Count == 1 ? Path : Paths.FirstOrDefault(p => git.BlobId(commit, $"{p}/hash.json") is not null) ?? Path;

	private string Under(string name) => Category.Length == 0 ? name : $"{Category}/{name}";

	public static List<CharacterFolder> Discover(GitRepository git, IEnumerable<string> categories) =>
		categories
			.SelectMany(category => git
				.Lines("log", "--first-parent", "--format=", "--name-only", "--", $"{category}/*/hash.json")
				.Select(path => path.Split('/'))
				.Where(parts => parts.Length == 3)
				.Select(parts => (Category: parts[0], Name: parts[1])))
			.Distinct()
			.GroupBy(f => (f.Category, Key: f.Name.ToUpperInvariant()))
			.Select(g => new CharacterFolder(g.Key.Category, g.First().Name) { Spellings = [.. g.Select(f => f.Name)] })
			.OrderBy(f => f.Category, StringComparer.Ordinal)
			.ThenBy(f => f.Name, StringComparer.Ordinal)
			.ToList();
}
