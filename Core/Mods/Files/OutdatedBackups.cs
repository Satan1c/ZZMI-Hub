using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

internal static class OutdatedBackups
{
	public static ILookup<string, string> ByLastWritten(IReadOnlyList<string> written, ModFiles files, BackupStore backups)
	{
		var backedUp = FoldersIn(files).SelectMany(backups.RecordedIn).ToList();

		if (backedUp.Count == 0)
			return backedUp.ToLookup(path => path);

		return ByLastWritten(written, backedUp, Grouped(backedUp.Concat(written), files));
	}

	public static IReadOnlyDictionary<string, Message> HeldBack(IReadOnlyList<string> written, ModFiles files, BackupStore backups)
	{
		var folders = FoldersIn(files);
		var heldBack = new Dictionary<string, Message>(ModFiles.PathComparer);
		var outdated = ByLastWritten(written, files, backups).SelectMany(mod => mod);
		var unusable = folders.Select(folder => (Folder: folder, Failure: backups.ReadObstacleIn(folder)))
			.Concat(written.Select(path => (Folder: Path.GetDirectoryName(path)!, Failure: backups.ObstacleTo(path))))
			.Concat(outdated.Select(path => (Folder: Path.GetDirectoryName(path)!, Failure: backups.ObstacleToForgetting(path))))
			.Where(found => found.Failure is not null)
			.ToList();
		if (unusable.Count == 0)
			return heldBack;

		var groups = Grouped(folders.SelectMany(backups.RecordedIn).Concat(written), files);
		foreach (var (folder, failure) in unusable)
		{
			var mods = ModsWithFilesIn(folder, groups);

			foreach (var path in written.Where(path => groups.FoldersOf(path).Any(mods.Contains)))
				heldBack.TryAdd(path, failure!);
		}

		return heldBack;
	}

	private static HashSet<string> ModsWithFilesIn(string folder, FolderGroups groups) =>
		groups.FoldersOf(Path.Combine(folder, BackupList.FileName))
			.Concat(groups.FoldersWithFilesIn(folder))
			.SelectMany(groups.With)
			.ToHashSet(ModFiles.PathComparer);

	private static IReadOnlyList<string> FoldersIn(ModFiles files) => BackupFolders.Within(files.Root, []);

	private static FolderGroups Grouped(IEnumerable<string> paths, ModFiles files)
	{
		var groups = new FolderGroups(files);

		foreach (var path in paths)
			groups.Join(groups.FoldersOf(path));

		return groups;
	}

	private static ILookup<string, string> ByLastWritten(IReadOnlyList<string> written, List<string> backedUp, FolderGroups groups)
	{
		var last = new Dictionary<HashSet<string>, string>(ReferenceEqualityComparer.Instance);
		foreach (var path in written)
		{
			if (ModOf(path) is { } mod)
				last[mod] = path;
		}

		return backedUp
			.Where(path => ModOf(path) is { } mod && last.ContainsKey(mod))
			.ToLookup(path => last[ModOf(path)!], ModFiles.PathComparer);

		HashSet<string>? ModOf(string path) => groups.FoldersOf(path) is [var folder, ..] ? groups.With(folder) : null;
	}
}
