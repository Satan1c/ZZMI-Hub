namespace ZZMI_Hub.Data.FixerData.Model;

public readonly record struct FixerSource(string Label, string Repository, string? Commit);

public static class FixerSources
{
	private const string HistoryLabel = "Assets";

	public static IReadOnlyList<FixerSource> Split(string source) =>
		[.. source.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Parse)];

	private static FixerSource Parse(string part)
	{
		var space = part.IndexOf(' ');
		var (label, location) = space < 0 ? (HistoryLabel, part) : (Display(part[..space]), part[(space + 1)..].Trim());

		var at = location.LastIndexOf('@');
		if (at < 0)
			return new FixerSource(label, location, null);

		var commit = location[(at + 1)..].Trim();
		return new FixerSource(label, location[..at].Trim(), commit.Length == 0 ? null : commit);
	}

	private static string Display(string word) =>
		word.Equals("lods", StringComparison.OrdinalIgnoreCase) ? "LoDs" : char.ToUpperInvariant(word[0]) + word[1..];
}
