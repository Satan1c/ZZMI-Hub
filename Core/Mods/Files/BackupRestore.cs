using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

public sealed class BackupRestore
{
	internal const string LegacyListName = "zzmi-hub-created.txt";

	private readonly Lazy<InstallationId> _installation = new(InstallationId.Load);
	private readonly List<string> _restored = [];
	private readonly List<LeftFile> _left = [];
	private readonly List<RejectedEntry> _rejected = [];
	private readonly List<(string Path, Message Problem)> _unread = [];

	private BackupRestore()
	{
	}

	public static RestoreOutcome All(string root)
	{
		var restore = new BackupRestore();
		var plan = RestorePlan.For(root, restore._unread, restore._installation);

		restore._left.AddRange(plan.Left);
		foreach (var folder in plan.Folders)
			restore.RestoreFolder(folder);

		return new RestoreOutcome(
			restore._restored,
			restore._left,
			restore._rejected,
			[.. restore._unread.Select(folder => folder.Problem)],
			plan.UnlistedBackups,
			InstallationId.FailureOf(restore._installation));
	}

	private void RestoreFolder(FolderBackups folder)
	{
		var list = folder.List;

		// After a stop, the entry of a created file without its backup would delete the restored file.
		if (list.NoteChanged([.. folder.BackedUp.Select(path => Path.GetFileName(path))]) && !Succeeds(list.Save, list.Path))
		{
			LeaveRest(folder.Files);
			return;
		}

		Reject(list.Path, list.Rejected);

		if (!PutBackAll(folder) || !RemoveAdded(folder))
			return;

		Succeeds(list.Finish, list.Path);
		Succeeds(() => LeaveListedFiles(folder), folder.LegacyList);
	}

	private bool PutBackAll(FolderBackups folder)
	{
		var failed = folder.BackedUp.Where(path => !Succeeds(() => PutBack(path), path)).ToList();

		if (failed.Count > 0)
			LeaveRest(folder.Added);

		return failed.Count == 0;
	}

	private bool RemoveAdded(FolderBackups folder) =>
		folder.Added.Where(path => !Succeeds(() => Remove(path, folder.List.IsAsCreated(Path.GetFileName(path))), path)).ToList() is [];

	private bool Succeeds(Action change, string path)
	{
		if (WriteAccess.FailureOf(path, change) is not { } failure)
			return true;

		_left.Add(new LeftFile(path, failure.Code, failure.Cause));
		return false;
	}

	private void LeaveRest(IEnumerable<string> paths) => _left.AddRange(paths.Select(path => new LeftFile(path, MessageCode.RestoreModLeft)));

	private void PutBack(string path)
	{
		AtomicFile.Replace(path + BackupStore.Extension, path);
		_restored.Add(path);
	}

	private void Remove(string path, bool isAsWritten)
	{
		if (!isAsWritten)
		{
			_left.Add(new LeftFile(path, MessageCode.RestoreFileLeft));
			return;
		}

		AtomicFile.Delete(path);
		_restored.Add(path);
	}

	private void LeaveListedFiles(FolderBackups folder)
	{
		var list = folder.LegacyList;
		if (!File.Exists(list) || RealPath.IsLink(list))
			return;

		var entries = File.ReadAllLines(list).Distinct().ToLookup(BackupStore.IsPlainFileName);
		_left.AddRange(entries[true].Select(name => Path.Combine(Path.GetDirectoryName(list)!, name)).Where(File.Exists)
			.Select(path => new LeftFile(path, MessageCode.RestoreFileLeft)));

		Reject(list, entries[false]);

		if (folder.UnlistedBackups == 0)
			File.Delete(list);
	}

	private void Reject(string list, IEnumerable<string> entries) => _rejected.AddRange(entries.Select(entry => new RejectedEntry(list, entry)));
}
