using System.Text.RegularExpressions;

namespace ZZMI_Hub.Data.Generator.Snapshots;

internal sealed record DumpFile(string Path, bool IsBinary)
{
	private const string UnhashedSuffix = "-vb.buf";

	public bool IsUnhashed => Path.EndsWith(UnhashedSuffix, StringComparison.Ordinal);

	public string HeaderPath => IsUnhashed ? $"{Stem}.fmt" : IsBinary ? System.IO.Path.ChangeExtension(Path, ".fmt") : Path;

	private string Stem => Path[..^UnhashedSuffix.Length];

	public static DumpFile Unhashed(string stem) => new(stem + UnhashedSuffix, IsBinary: true);

	public string PartIndexPath(string partClass) => $"{Stem}{partClass}-ib.buf";
}

internal static partial class DumpFiles
{
	[GeneratedRegex(@"(?<class>[A-Z])-ib=(?<hash>[0-9a-f]{8})\.txt$", RegexOptions.IgnoreCase)]
	private static partial Regex IndexDumpRegex();

	public static string Stem(string folderPath, string component) => $"{folderPath}/{Path.GetFileName(folderPath)}{component}";

	public static DumpFile? UnhashedDump(IReadOnlyCollection<string> files, string stem)
	{
		var dump = DumpFile.Unhashed(stem);

		return files.Contains(dump.Path) && files.Contains(dump.HeaderPath) ? dump : null;
	}

	public static DumpFile? VertexDump(IReadOnlyCollection<string> files, string positionHash, string stem) =>
		files
			.Where(f => f.EndsWith($"-vb0={positionHash}.txt", StringComparison.OrdinalIgnoreCase)
				|| (f.EndsWith($"-vb0={positionHash}.buf", StringComparison.OrdinalIgnoreCase) && files.Contains(Path.ChangeExtension(f, ".fmt"))))
			.Order(StringComparer.Ordinal)
			.Select(f => new DumpFile(f, f.EndsWith(".buf", StringComparison.OrdinalIgnoreCase)))
			.FirstOrDefault() ?? UnhashedDump(files, stem);

	public static List<DumpFile> NamedVertexDumps(IReadOnlyCollection<string> files, string prefix)
	{
		var name = new Regex($"^{Regex.Escape(prefix)}[A-Z]?-vb0=[0-9a-f]{{8}}\\.(txt|buf)$", RegexOptions.IgnoreCase);

		return files
			.Where(f => name.IsMatch(Path.GetFileName(f)) && (f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || files.Contains(Path.ChangeExtension(f, ".fmt"))))
			.Order(StringComparer.Ordinal)
			.Select(f => new DumpFile(f, f.EndsWith(".buf", StringComparison.OrdinalIgnoreCase)))
			.ToList();
	}

	public static Dictionary<string, string> IndexDumps(IEnumerable<string> files, string ibHash) =>
		files
			.Select(f => (File: f, Match: IndexDumpRegex().Match(f)))
			.Where(x => x.Match.Success && x.Match.Groups["hash"].Value.Equals(ibHash, StringComparison.OrdinalIgnoreCase))
			.GroupBy(x => x.Match.Groups["class"].Value)
			.ToDictionary(g => g.Key, g => g.First().File);

	public static string? IndexBuffer(IEnumerable<string> files, string ibHash) =>
		files.Where(f => f.EndsWith($"-ib={ibHash}.buf", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal).FirstOrDefault();
}
