using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using ZZMI_Hub.Core.Git;

namespace ZZMI_Hub.Data.Generator.Git;

public sealed record CommitInfo(string Sha, DateTimeOffset Date, string Subject);

public sealed class GitRepository(string path) : IDisposable
{
	private readonly ObjectReader _objects = new(System.IO.Path.GetFullPath(path));
	private readonly ConcurrentDictionary<(string Commit, string Directory), TreeListing> _trees = [];
	private readonly object _gate = new();
	private ChangeHistory? _history;
	private int _idLength;

	public string Path { get; } = System.IO.Path.GetFullPath(path);

	public string Run(params string[] arguments) => Run(null, arguments);

	public string Run(TimeSpan? timeout, params string[] arguments) =>
		GitProcess.Output(arguments, Path, timeout);

	public IEnumerable<string> Lines(params string[] arguments) =>
		Run(arguments).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

	public List<CommitInfo> Commits(IEnumerable<string> folders, bool includeDumps)
	{
		lock (_gate)
			_history ??= ChangeHistory.Parse(Lines(ChangeHistory.LogArguments), IgnoresCase());

		return _history.Touching(folders, includeDumps);
	}

	public List<string> ListFiles(string commit, string directory)
	{
		var folder = directory.TrimEnd('/');

		return Tree(commit, folder).Paths(folder);
	}

	public string? Show(string commit, string file) =>
		Blob(Name(commit, file)) is { } blob ? Decode(blob.Content) : null;

	public (string Text, bool Whole)? ShowStart(string commit, string file, int maxBytes) =>
		Blob(Name(commit, file), maxBytes) is { } blob ? (Decode(blob.Content), blob.Content.Length == blob.Size) : null;

	public byte[]? ShowBytes(string commit, string file) => Blob(Name(commit, file))?.Content;

	public string? BlobId(string commit, string file)
	{
		var slash = file.LastIndexOf('/');

		return Tree(commit, slash < 0 ? "" : file[..slash]).IdOf(file[(slash + 1)..]);
	}

	public string Head() => Run("rev-parse", "--short", "HEAD").Trim();

	public DateTimeOffset HeadDate() =>
		DateTimeOffset.FromUnixTimeSeconds(long.Parse(Run("log", "-1", "--format=%ct", "HEAD").Trim(), CultureInfo.InvariantCulture));

	public void Dispose() => _objects.Dispose();

	private static string Name(string commit, string file) => $"{commit}:{file}";

	private bool IgnoresCase() =>
		GitProcess.Execute(["config", "--bool", "core.ignorecase"], Path)
			is (0, var value, _) && value.Trim() == "true";

	private GitObject? Blob(string name, int maxBytes = int.MaxValue) =>
		_objects.Read(name, maxBytes) is { Type: "blob" } blob ? blob : null;

	private TreeListing Tree(string commit, string directory) =>
		_trees.GetOrAdd((commit, directory), key =>
			_objects.Read(Name(key.Commit, key.Directory)) is { Type: "tree" } tree
				? TreeListing.Parse(tree.Content, IdLength)
				: TreeListing.Empty);

	private int IdLength
	{
		get
		{
			lock (_gate)
				return _idLength != 0 ? _idLength : _idLength = ReadIdLength();
		}
	}

	private int ReadIdLength() => Run("rev-parse", "--show-object-format").Trim() == "sha256" ? 32 : 20;

	private static string Decode(byte[] content)
	{
		var skip = content.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0;

		return Encoding.UTF8.GetString(content, skip, content.Length - skip);
	}
}
