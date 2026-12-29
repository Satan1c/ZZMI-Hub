using ZZMI_Hub.Core.Buffers.Dumps;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Data.FixerData.Dumps;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;

namespace ZZMI_Hub.Data.Generator.Snapshots;

internal sealed class SnapshotReader(GitRepository git, IProgress<string>? progress = null)
{
	private const int HeaderBytes = 16 * 1024;

	private readonly Dictionary<string, DumpHeader> _headers = [];
	private readonly IndexCountReader _indexCounts = new(git, progress);
	private readonly WarningLog _warnings = new(progress);

	public CharacterVersion? Read(CharacterFolder folder, CommitInfo commit, StaleDumps stale)
	{
		var path = folder.PathAt(git, commit.Sha);
		var file = $"{path}/hash.json";
		var json = git.Show(commit.Sha, file);
		if (json is null || HashJson.Read(json, problem => _warnings.Add($"{file}: {problem}; skipped")) is not { } components)
			return null;

		var files = git.ListFiles(commit.Sha, path);
		foreach (var component in components)
		{
			var stem = DumpFiles.Stem(path, component.Name);
			var current = WithoutStaleHeader(files, component, commit.Sha, stem, stale);
			AddLayouts(folder, component, commit.Sha, current, stem);
			_indexCounts.Fill(component, commit.Sha, current, stem);
		}

		return new CharacterVersion
		{
			Date = DateOnly.FromDateTime(commit.Date.DateTime),
			Components = components,
		};
	}

	private List<string> WithoutStaleHeader(List<string> files, ComponentSnapshot component, string commit, string stem, StaleDumps stale)
	{
		if (DumpFiles.UnhashedDump(files, stem) is not { } dump)
			return files;

		var origin = stale.OriginOf(commit, component, dump);
		if (origin == DumpOrigin.ThisVersion)
			return files;

		if (origin == DumpOrigin.OlderVersion && DumpFiles.VertexDump(files, component.Position ?? "", stem) == dump)
			_warnings.Add($"{dump.Path}: older than position hash {component.Position}; its .fmt is not used for {component.Name}");

		return files.Where(file => file != dump.HeaderPath).ToList();
	}

	private void AddLayouts(CharacterFolder folder, ComponentSnapshot snapshot, string commit, List<string> files, string stem)
	{
		snapshot.Layouts = snapshot.Position is null
			? NamedLayouts(folder, snapshot, commit, files, stem)
			: LayoutsOf(commit, DumpFiles.VertexDump(files, snapshot.Position, stem));
	}

	private LayoutSet? NamedLayouts(CharacterFolder folder, ComponentSnapshot snapshot, string commit, List<string> files, string stem)
	{
		var layouts = DumpFiles.NamedVertexDumps(files, folder.Name + snapshot.Name)
			.Select(dump => LayoutsOf(commit, dump))
			.OfType<LayoutSet>()
			.ToList();
		if (layouts.Count == 0)
			return LayoutsOf(commit, DumpFiles.UnhashedDump(files, stem));

		if (layouts.Skip(1).Any(l => !SameLayouts(l, layouts[0])))
		{
			progress?.Report($"{folder.Name} {snapshot.Name} at {commit[..7]}: its vb0 dumps have different layouts; none used");
			return null;
		}

		return layouts[0];
	}

	private LayoutSet? LayoutsOf(string commit, DumpFile? dump)
	{
		if (dump is null)
			return null;

		var layout = Header(commit, dump.HeaderPath).Layout;
		if (layout.Elements.Count > 0)
			return BufferRoles.Split(layout).ToLayoutSet();

		_warnings.Add($"{dump.HeaderPath}: no readable elements; no layout");
		return null;
	}

	private static bool SameLayouts(LayoutSet a, LayoutSet b) =>
		a.Position.SequenceEqual(b.Position) && a.Blend.SequenceEqual(b.Blend) && a.Texcoord.SequenceEqual(b.Texcoord);

	private DumpHeader Header(string commit, string file)
	{
		var blob = git.BlobId(commit, file)!;
		if (!_headers.TryGetValue(blob, out var header))
			_headers[blob] = header = DumpHeader.Parse(HeaderText(commit, file));

		return header;
	}

	private string HeaderText(string commit, string file)
	{
		var (start, whole) = git.ShowStart(commit, file, HeaderBytes)!.Value;

		return whole || start.Contains(DumpHeader.VertexDataMarker, StringComparison.Ordinal) ? start : git.Show(commit, file)!;
	}
}
