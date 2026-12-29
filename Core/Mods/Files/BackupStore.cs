using System.Buffers;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

public sealed class BackupStore(bool refresh = false)
{
	public const string Extension = ".back";
	private static readonly SearchValues<char> NotInName =
		SearchValues.Create(['/', '\\', ':', '\r', '\n', .. Path.GetInvalidFileNameChars()]);

	private readonly List<string> _saved = [];
	private readonly HashSet<string> _written = new(ModFiles.PathComparer);
	private readonly Dictionary<string, BackupList> _lists = new(ModFiles.PathComparer);
	private readonly Dictionary<BackupList, Message?> _rehearsed = [];
	private readonly List<Message> _damaged = [];
	private readonly Lazy<InstallationId> _installation = new(InstallationId.Load);
	private IReadOnlyDictionary<string, Message>? _heldBack;
	private ILookup<string, string>? _outdated;
	private Message? _listFailure;

	public bool KeepsOriginals { get; init; } = true;

	public IReadOnlyList<string> Saved => _saved;

	public IReadOnlyList<Message> Failures => [.. new[] { InstallationId.FailureOf(_installation), _listFailure }.OfType<Message>(), .. _damaged];

	public void Save(string path, string staged)
	{
		_written.Add(path);

		if (IsCreatedAgain(path))
			NoteCreatedAgain(path, staged);
		else if (StaysWithoutBackup(path))
			return;
		else if (IsNew(path))
			NoteCreated(path, staged);
		else if (refresh)
			Refresh(path);
		else
			Keep(path);
	}

	public static bool IsPlainFileName(string entry) =>
		!string.IsNullOrWhiteSpace(entry) && entry is not ("." or "..") && !entry.AsSpan().ContainsAny(NotInName);

	internal void HoldBack(IReadOnlyList<string> paths, ModFiles files)
	{
		if (refresh && paths.Count > 0)
			_heldBack = OutdatedBackups.HeldBack(paths, files, this);
	}

	internal Message? ObstacleTo(string path)
	{
		var list = ListIn(Path.GetDirectoryName(path)!);
		if ((ReadObstacle(list) ?? _heldBack?.GetValueOrDefault(path)) is { } failure)
			return failure;

		if (refresh && ObstacleToBackupOf(path) is { } stuck)
			return stuck;

		return NeedsOriginal(path) && (refresh || !list.IsNotedAsChanged(Path.GetFileName(path))) ? Rehearse(list) : null;
	}

	internal Message? ObstacleToForgetting(string path) => ObstacleToBackupOf(path) ?? Rehearse(ListIn(Path.GetDirectoryName(path)!));

	private static Message? ObstacleToBackupOf(string path) => HasBackup(path) ? WriteAccess.ObstacleToReplacing(path + Extension) : null;

	internal void Prepare(IReadOnlyList<string> paths, ModFiles files)
	{
		foreach (var path in paths)
			ListOf(path);

		if (refresh && paths.Count > 0)
			_outdated = OutdatedBackups.ByLastWritten(paths, files, this);
	}

	internal void NoteWritten(string path)
	{
		foreach (var outdated in _outdated?[path].Where(file => !_written.Contains(file)) ?? [])
			Forget(outdated);
	}

	internal bool HasRehearsedIn(string folder) => _lists.TryGetValue(folder, out var list) && _rehearsed.TryGetValue(list, out var failure) && failure is null;

	internal Message? ReadObstacleIn(string folder) => ReadObstacle(ListIn(folder));

	internal IEnumerable<string> RecordedIn(string folder) => ListIn(folder).Names.Select(name => Path.Combine(folder, name));

	private void Forget(string path)
	{
		// A stop can come before the backup is deleted, so the entry first says that the file is its own original.
		var list = ListOf(path);
		if (HasBackup(path) && list.NoteAsOriginal(Path.GetFileName(path)))
			Store(list);

		AtomicFile.Delete(path + Extension);
		Unlist(path);
	}

	private void NoteCreated(string path, string staged)
	{
		var list = ListOf(path);

		list.NoteCreated(Path.GetFileName(path), FileStamp.Of(staged));
		Store(list);

		if (HasBackup(path))
			AtomicFile.Delete(path + Extension);
	}

	private void NoteCreatedAgain(string path, string staged)
	{
		var list = ListOf(path);

		list.NoteCreatedAgain(Path.GetFileName(path), FileStamp.Of(staged));
		Store(list);
	}

	private void Keep(string path)
	{
		// The entry goes first: after a stop, a backup without an entry would stay behind.
		NoteChanged(path);

		if (HasBackup(path))
			return;

		var back = path + Extension;
		if (!TryLink(path, back))
			CopyAside(path, back);

		_saved.Add(back);
	}

	private void Refresh(string path)
	{
		var back = path + Extension;

		// The backup goes first: after a stop, an entry without the new backup would bring the old one back.
		AtomicFile.Write(back, temporary => LinkOrCopy(path, temporary));
		_saved.Add(back);

		NoteChanged(path);
	}

	private void NoteChanged(string path)
	{
		var list = ListOf(path);

		if (list.NoteChanged(Path.GetFileName(path)) && TryStore(list) is { } failure)
			throw new MessageException(failure);
	}

	private static void LinkOrCopy(string path, string target)
	{
		if (!TryLink(path, target))
			File.Copy(path, target);
	}

	private static bool TryLink(string path, string back)
	{
		// On Windows both names share the read-only flag, which is cleared before the file is replaced.
		if (RealPath.IsLink(path) || OperatingSystem.IsWindows() && new FileInfo(path).IsReadOnly)
			return false;

		try
		{
			// The link keeps the old content, because new content always arrives as another file that takes over the name.
			HardLink.Create(back, path);
			return true;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException && !Path.Exists(back))
		{
			// Some file systems, such as exFAT, have no hard links.
			return false;
		}
	}

	private static void CopyAside(string path, string back)
	{
		var temporary = AtomicFile.Stage(back, staged => File.Copy(path, staged));

		try
		{
			File.Move(temporary, back, overwrite: false);
		}
		finally
		{
			AtomicFile.Discard(temporary);
		}
	}

	internal static bool HasBackup(string path) => File.Exists(path + Extension) && !RealPath.IsLink(path + Extension);

	private bool NeedsOriginal(string path) => !IsCreatedAgain(path) && !StaysWithoutBackup(path) && !IsNew(path);

	private bool IsCreatedAgain(string path) => !refresh && IsAsCreated(path);

	private bool StaysWithoutBackup(string path) => !KeepsOriginals && !HasBackup(path);

	private bool IsNew(string path) => !File.Exists(path) && (refresh || !HasBackup(path));

	private bool IsAsCreated(string path) => ListOf(path).IsAsCreated(Path.GetFileName(path));

	private void Unlist(string path)
	{
		var list = ListOf(path);
		if (list.Remove(Path.GetFileName(path)))
			Store(list);
	}

	private BackupList ListOf(string path)
	{
		var list = ListIn(Path.GetDirectoryName(path)!);

		return list.ReadFailure is { } failure ? throw new MessageException(failure) : list;
	}

	private BackupList ListIn(string folder)
	{
		if (!_lists.TryGetValue(folder, out var list))
			_lists[folder] = list = BackupList.Open(folder, _installation);

		return list;
	}

	private static Message? ReadObstacle(BackupList list) => NotListed(list.ReadFailure);

	private Message? Rehearse(BackupList list)
	{
		if (!_rehearsed.TryGetValue(list, out var failure))
			_rehearsed[list] = failure = NotListed(WriteAccess.FailureOf(list.Path, list.Rehearse));

		return failure;
	}

	private static Message? NotListed(Message? failure) => failure is null ? null : Message.Of(MessageCode.ModNotListed).Because(failure);

	private void Store(BackupList list)
	{
		var failure = TryStore(list);
		_listFailure ??= failure;
	}

	private Message? TryStore(BackupList list)
	{
		var wasDamaged = list.IsDamaged;
		if (WriteAccess.FailureOf(list.Path, list.Save) is { } failure)
			return failure;

		if (wasDamaged)
			_damaged.Add(Message.Of(MessageCode.BackupListDamaged, list.Path));

		return null;
	}
}
