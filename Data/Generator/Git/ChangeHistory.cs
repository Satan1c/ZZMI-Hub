namespace ZZMI_Hub.Data.Generator.Git;

internal sealed class ChangeHistory
{
	public const char CommitMark = '\u0001';

	public static readonly string[] LogArguments =
	[
		"-c", "core.quotePath=false", "log", "--first-parent", "--reverse", "--no-renames", "--name-only",
		$"--format={CommitMark}%H%x09%cI%x09%s", "--", "*hash.json", "*-vb0=*", "*.fmt", "*-vb.buf",
	];

	private const string DumpMarker = "-vb0=";

	private readonly List<(CommitInfo Commit, string[] Files)> _commits;
	private readonly StringComparison _comparison;

	private ChangeHistory(List<(CommitInfo, string[])> commits, bool ignoreCase)
	{
		_commits = commits;
		_comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
	}

	public static ChangeHistory Parse(IEnumerable<string> lines, bool ignoreCase)
	{
		var commits = new List<(CommitInfo, string[])>();
		CommitInfo? current = null;
		var files = new List<string>();

		foreach (var line in lines)
		{
			if (line[0] != CommitMark)
			{
				files.Add(line);
				continue;
			}

			if (current is not null)
				commits.Add((current, [.. files]));

			current = Commit(line[1..]);
			files.Clear();
		}

		if (current is not null)
			commits.Add((current, [.. files]));

		return new ChangeHistory(commits, ignoreCase);
	}

	public List<CommitInfo> Touching(IEnumerable<string> folders, bool includeDumps)
	{
		var prefixes = folders.Select(folder => folder + "/").ToList();

		return
		[
			.. _commits
				.Where(entry => entry.Files.Any(file => Matches(file, prefixes, includeDumps)))
				.Select(entry => entry.Commit),
		];
	}

	private bool Matches(string file, List<string> prefixes, bool includeDumps) =>
		prefixes.Any(prefix => file.StartsWith(prefix, _comparison)
			&& IsTracked(file.AsSpan(prefix.Length), includeDumps));

	private static bool IsTracked(ReadOnlySpan<char> inFolder, bool includeDumps) =>
		inFolder.SequenceEqual("hash.json") || (includeDumps && IsVertexDump(inFolder));

	private static bool IsVertexDump(ReadOnlySpan<char> file) =>
		file.Contains(DumpMarker, StringComparison.Ordinal)
		|| file.EndsWith(".fmt", StringComparison.Ordinal)
		|| file.EndsWith("-vb.buf", StringComparison.Ordinal);

	private static CommitInfo Commit(string line)
	{
		var parts = line.Split('\t', 3);

		return new CommitInfo(parts[0], DateTimeOffset.Parse(parts[1]), parts.ElementAtOrDefault(2) ?? "");
	}
}
