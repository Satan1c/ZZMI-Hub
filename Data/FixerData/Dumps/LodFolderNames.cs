using System.Text.RegularExpressions;

namespace ZZMI_Hub.Data.FixerData.Dumps;

public sealed record LodFolderGroup(string Character, string Base, IReadOnlyList<(int Level, string Folder)> Levels);

public static partial class LodFolderNames
{
	[GeneratedRegex(@"^(?<name>.+?)LoD(?<levels>\d+)$")]
	private static partial Regex FolderRegex();

	public static List<LodFolderGroup> Group(IEnumerable<string> folders) =>
		folders
			.Select(path => (Path: path, Match: FolderRegex().Match(Leaf(path))))
			.Where(x => x.Match.Success && x.Match.Groups["levels"].Value.Length == 1)
			.GroupBy(x => x.Match.Groups["name"].Value, StringComparer.OrdinalIgnoreCase)
			.Select(g => (Character: g.Key, Levels: OnePerLevel(g.Select(x => (Level: int.Parse(x.Match.Groups["levels"].Value), x.Path)))))
			.Where(g => g.Levels.ContainsKey(0) && g.Levels.Count > 1)
			.Select(g => new LodFolderGroup(g.Character, g.Levels[0], Lighter(g.Levels)))
			.OrderBy(g => g.Character, StringComparer.Ordinal)
			.ToList();

	public static int Depth(string path) => path.Count(c => c == '/');

	public static string Leaf(string path) => path[(path.LastIndexOf('/') + 1)..];

	public static string Parent(string path) => path.LastIndexOf('/') is var cut and >= 0 ? path[..cut] : "";

	private static IReadOnlyList<(int Level, string Folder)> Lighter(Dictionary<int, string> levels) =>
		[.. levels.Where(l => l.Key > 0).OrderBy(l => l.Key).Select(l => (l.Key, l.Value))];

	private static Dictionary<int, string> OnePerLevel(IEnumerable<(int Level, string Path)> folders) =>
		folders.GroupBy(f => f.Level).ToDictionary(g => g.Key, g => Preferred(g.Select(f => f.Path)));

	private static string Preferred(IEnumerable<string> copies) =>
		copies.OrderByDescending(Depth).ThenBy(path => path, StringComparer.Ordinal).First();
}
