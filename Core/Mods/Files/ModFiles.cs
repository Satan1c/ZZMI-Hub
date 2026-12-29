using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

public sealed class ModFiles(string root)
{
	private sealed record Version(int Step, string Ini, byte[] Content);

	private readonly Dictionary<string, byte[]> _staged = new(PathComparer);
	private readonly Dictionary<string, List<Version>> _versions = new(PathComparer);
	private readonly Dictionary<string, List<(int Step, string Ini)>> _kept = new(PathComparer);
	private readonly Dictionary<string, (int Step, string Ini, string Original)> _copies = new(PathComparer);
	private readonly Dictionary<string, HashSet<string>> _readers = new(PathComparer);
	private readonly ReadersOfAll _readersOfAll = new();
	private readonly Dictionary<object, int> _stepOrder = new(ReferenceEqualityComparer.Instance);
	private readonly DiskFiles _disk = new();
	private readonly HashSet<string>? _looked;
	private (int Step, string Ini)? _running;

	private const int ChunkSize = 64 * 1024;
	private const int OutsideSteps = -1;

	public static StringComparer PathComparer => StringComparer.OrdinalIgnoreCase;

	private ModFiles(ModFiles library) : this(library.Root)
	{
		_disk = library._disk;
		_stepOrder = library._stepOrder;
		_looked = new HashSet<string>(PathComparer);
		IsHeld = library.IsHeld;
	}

	public string Root { get; } = Path.GetFullPath(root);

	internal SharedInis Inis => _disk.Inis;

	internal string? Running => _running?.Ini;

	internal Func<string, bool> IsHeld { get; init; } = _ => false;

	public IReadOnlyCollection<string> Staged => _staged.Keys;

	public IReadOnlyList<string> Changed => _staged.Keys.Where(IsChanged).Order(StringComparer.Ordinal).ToList();

	public IReadOnlySet<string> ChangedBy()
	{
		var authors = new HashSet<string>(PathComparer);

		foreach (var path in Changed)
		{
			authors.Add(path);
			authors.UnionWith(_versions[path].Select(v => v.Ini));
		}

		return authors;
	}

	internal ILookup<string, string> ChangedPerAuthor() =>
		Changed.SelectMany(path => _versions[path].Select(version => (version.Ini, Path: path))).ToLookup(change => change.Ini, change => change.Path, PathComparer);

	public IReadOnlySet<string> ReadersOf(string ini) => new HashSet<string>([.. NotedReadersOf(ini), .. _readersOfAll.Of(ini)], PathComparer);

	private HashSet<string> NotedReadersOf(string ini) => _readers.GetValueOrDefault(ini) ?? [];

	public void InStep(object step, string ini, Action action)
	{
		var outer = _running;

		_running = (OrderOf(step), ini);
		try
		{
			action();
		}
		finally
		{
			_running = outer;
		}
	}

	private int OrderOf(object step)
	{
		if (!_stepOrder.TryGetValue(step, out var order))
			_stepOrder[step] = order = _stepOrder.Count;

		return order;
	}

	internal void SetOrder(IEnumerable<object> steps)
	{
		foreach (var step in steps)
			OrderOf(step);
	}

	internal ModFiles CopyToRunAhead() => new(this);

	internal bool TryTakeOver(ModFiles ahead, string ini)
	{
		if (ahead._looked!.Any(path => _versions.ContainsKey(path) || _kept.GetValueOrDefault(path) is { Count: > 0 }))
			return false;

		foreach (var (path, versions) in ahead._versions)
			(_versions[path], _staged[path]) = (versions, ahead._staged[path]);

		foreach (var (path, kept) in ahead._kept)
			_kept[path] = kept;

		foreach (var (path, copy) in ahead._copies)
			_copies[path] = copy;

		if (ahead._readersOfAll.Has(ini))
			_readersOfAll.NoteRead(ini);

		return true;
	}

	private string Look(string path)
	{
		_looked?.Add(path);

		return path;
	}

	public bool Exists(string path) => Visible(path) is not null || File.Exists(path);

	public long Length(string path) => Visible(path)?.Length ?? new FileInfo(path).Length;

	public byte[] Read(string path) => Visible(path, forUse: true) ?? FromDisk(path);

	public byte[] ReadBeforeStep(string path) =>
		OriginalInStep(path) is { } original
			? ReadBeforeStep(original)
			: Visible(path, forUse: true, ownWrites: false) ?? (File.Exists(path) ? FromDisk(path) : Read(path));

	private string? OriginalInStep(string path) =>
		_running is { } running && _copies.TryGetValue(path, out var copy) && (copy.Step, copy.Ini) == running ? copy.Original : null;

	private byte[] FromDisk(string path) => _disk.Read(path);

	private byte[]? Visible(string path, bool forUse = false, bool ownWrites = true)
	{
		Look(path);

		if (_running is not { } running)
			return _staged.GetValueOrDefault(path);

		var version = _versions.GetValueOrDefault(path)?.LastOrDefault(v => v.Step < running.Step || ownWrites && v.Step == running.Step && v.Ini == running.Ini);
		if (forUse && version is { Step: not OutsideSteps } && !PathComparer.Equals(version.Ini, running.Ini))
			NoteReaderOfChange(path, version, running.Ini);

		return version?.Content;
	}

	private void NoteReaderOfChange(string path, Version version, string reader)
	{
		if (!NotedReadersOf(version.Ini).Contains(reader) && IsChanged(path, version.Content))
			NoteReader(version.Ini, reader);
	}

	public void NoteRead(string author)
	{
		if (_running is { } running && !PathComparer.Equals(author, running.Ini))
			NoteReader(author, running.Ini);
	}

	internal void NoteChangedIni(string ini) => _readersOfAll.NoteChange(ini);

	internal void NoteReadOfAll()
	{
		if (_running is { } running)
			_readersOfAll.NoteRead(running.Ini);
	}

	private void NoteReader(string author, string reader)
	{
		if (!_readers.TryGetValue(author, out var readers))
			_readers[author] = readers = new HashSet<string>(PathComparer);

		readers.Add(reader);
	}

	public void Withdraw(string ini)
	{
		foreach (var kept in _kept.Values)
			kept.RemoveAll(keeper => PathComparer.Equals(keeper.Ini, ini));

		foreach (var (path, versions) in _versions.ToList())
		{
			if (versions.RemoveAll(version => PathComparer.Equals(version.Ini, ini)) == 0)
				continue;

			if (versions.Count > 0)
			{
				_staged[path] = versions[^1].Content;
				continue;
			}

			_versions.Remove(path);
			_staged.Remove(path);
		}
	}

	public bool SameContent(string left, string right)
	{
		if (!Exists(left) || !Exists(right) || Length(left) != Length(right))
			return false;

		using var first = Open(left);
		using var second = Open(right);

		return SameContent(first, second);
	}

	internal static bool SameContent(Stream first, Stream second)
	{
		var (a, b) = (new byte[ChunkSize], new byte[ChunkSize]);

		while (true)
		{
			var readA = first.ReadAtLeast(a, ChunkSize, throwOnEndOfStream: false);
			var readB = second.ReadAtLeast(b, ChunkSize, throwOnEndOfStream: false);
			if (!a.AsSpan(0, readA).SequenceEqual(b.AsSpan(0, readB)))
				return false;

			if (readA < ChunkSize)
				return true;
		}
	}

	private Stream Open(string path) =>
		Visible(path, forUse: true) is { } staged ? new MemoryStream(staged, writable: false) : File.OpenRead(path);

	private bool IsChanged(string path) => IsChanged(path, _staged[path]);

	internal bool IsChanged(string path, byte[] content) => !_disk.Holds(path, content);

	internal bool IsRestoredWith(string ini, string path)
	{
		if (RealPath.Within(Root, ini) is not null && RealPath.Within(Root, path) is not null)
			return true;

		var folder = Path.GetDirectoryName(ini)!;
		while (SafePath.TryJoin(folder, path) is null)
			folder = Path.GetDirectoryName(folder)!;

		return RealPath.HasNoLinkBelow(folder, ini) && RealPath.HasNoLinkBelow(folder, path);
	}

	public void Write(string path, byte[] content)
	{
		var full = SafePath.TryJoin(Root, path) ?? throw new MessageException(MessageCode.FileOutsideOpenedFolder, path, Root);
		if (HubNames.IsReserved(Path.GetFileName(RealPath.Of(full))))
			throw new MessageException(MessageCode.FileNameReserved, path);

		if (!IsRestoredWith(Running ?? full, full) && IsChanged(full, content))
			throw new MessageException(MessageCode.FileBeyondRestore, path);

		_staged[Look(full)] = content;

		if (!_versions.TryGetValue(full, out var versions))
			_versions[full] = versions = [];

		versions.Add(_running is { } running ? new Version(running.Step, running.Ini, content) : new Version(OutsideSteps, "", content));
	}

	public void WriteCopy(string path, string original, byte[] content)
	{
		Write(path, content);

		if (_running is { } running)
			_copies[path] = (running.Step, running.Ini, original);
	}

	public WriteOutcome WriteShared(string path, byte[] content) =>
		WriteUnlessOther(path, content, InRunningStep(path)?.LastOrDefault(v => v.Ini != _running?.Ini));

	public bool Keep(string path)
	{
		if (_running is not { } running)
			return true;

		if (InRunningStep(path)?.LastOrDefault() is { } written && !IsAsBeforeStep(path, written.Content))
			return false;

		if (!_kept.TryGetValue(Look(path), out var kept))
			_kept[path] = kept = [];

		kept.Add(running);
		return true;
	}

	public WriteOutcome Claim(string path, byte[] content)
	{
		if (IsKeptInStep(path) && !IsAsBeforeStep(path, content))
			return WriteOutcome.Conflict;

		if (MustStay(path, content))
			return WriteOutcome.Held;

		return WriteUnlessOther(path, content, InRunningStep(path)?.LastOrDefault());
	}

	public bool MustStay(string path, byte[] content) => IsChanged(path, content) && IsHeld(path);

	public bool CanHold(string path, byte[] content) =>
		_staged.TryGetValue(Look(path), out var staged) ? staged.AsSpan().SequenceEqual(content) : !Path.Exists(path) || !IsChanged(path, content);

	private IEnumerable<Version>? InRunningStep(string path) =>
		_running is { } running ? _versions.GetValueOrDefault(Look(Path.GetFullPath(path)))?.Where(v => v.Step == running.Step) : null;

	private bool IsKeptInStep(string path) =>
		_running is { } running && _kept.TryGetValue(Look(path), out var kept) && kept.Any(keeper => keeper.Step == running.Step);

	private bool IsAsBeforeStep(string path, byte[] content) => ReadBeforeStep(path).AsSpan().SequenceEqual(content);

	private WriteOutcome WriteUnlessOther(string path, byte[] content, Version? earlier)
	{
		if (earlier is not null && !earlier.Content.AsSpan().SequenceEqual(content))
			return WriteOutcome.Conflict;

		Write(path, content);

		return earlier is null ? WriteOutcome.Written : WriteOutcome.AlreadyWritten;
	}

	public string Resolve(string relative, string baseDirectory)
	{
		var combined = AsSpelled(relative, baseDirectory);

		return File.Exists(combined) ? combined : _disk.Folders.MatchCase(combined);
	}

	internal static string AsSpelled(string relative, string baseDirectory)
	{
		// XXMI ignores a leading separator, but here it would make the path absolute.
		var name = WithoutLeadingSeparators(IniEncoding.AsLoaded(relative).Trim().Trim('"')).Replace('\\', Path.DirectorySeparatorChar);

		return Path.GetFullPath(Path.Combine(baseDirectory, name));
	}

	public static string WithoutLeadingSeparators(string name) => name.TrimStart('\\', '/');

	public IReadOnlyList<string> Commit(BackupStore? backups)
	{
		var written = Changed;
		var pending = new Dictionary<string, string>();

		// Created files go first: after a stop, a new run would not add a file that a changed .ini already names.
		var ordered = written.OrderBy(File.Exists).ToList();
		backups?.Prepare([.. ordered.Select(BackedUpAs)], this);

		try
		{
			foreach (var path in ordered)
				WriteNaming(path, () => pending[path] = AtomicFile.Stage(path, temporary => File.WriteAllBytes(temporary, _staged[path])));

			foreach (var path in ordered)
				WriteNaming(path, () => MoveIntoPlace(path, pending, backups));
		}
		finally
		{
			foreach (var temporary in pending.Values)
				AtomicFile.Discard(temporary);
		}

		_staged.Clear();
		_disk.Clear();
		_versions.Clear();
		_kept.Clear();
		_copies.Clear();
		_readers.Clear();
		_readersOfAll.Clear();
		return written;
	}

	private static void WriteNaming(string path, Action write)
	{
		if (WriteAccess.FailureOf(path, write) is { } failure)
			throw new MessageException(failure);
	}

	internal string BackedUpAs(string path) => RealPath.Within(Root, path) ?? path;

	private void MoveIntoPlace(string path, Dictionary<string, string> pending, BackupStore? backups)
	{
		var backedUpAs = BackedUpAs(path);

		backups?.Save(backedUpAs, pending[path]);
		AtomicFile.Replace(pending[path], path);
		backups?.NoteWritten(backedUpAs);

		pending.Remove(path);
		_staged.Remove(path);
		_disk.Release(path);
		_disk.Folders.Forget(path);
	}
}
