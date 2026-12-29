using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed record RestorePlan(IReadOnlyList<FolderBackups> Folders, IReadOnlyList<LeftFile> Left, int UnlistedBackups)
{
	private static readonly char[] Separators = [' ', '_', '-'];

	public static RestorePlan For(string root, List<(string Path, Message Problem)> unread, Lazy<InstallationId> installation)
	{
		var folders = BackupFolders.Within(root, unread).Select(folder => FolderBackups.In(folder, installation)).ToList();
		var unlisted = folders.Sum(folder => folder.UnlistedBackups);
		var linked = BackupFolders.LinkedElsewhere(root, folders.Select(folder => folder.Folder), installation);
		var obstacles = folders.SelectMany(ObstaclesIn, (folder, left) => (folder.Folder, Left: left)).ToList();
		if (obstacles.Count == 0 && unread.Count == 0)
			return new RestorePlan(folders, linked, unlisted);

		var groups = Grouped(root, folders);
		var blocked = obstacles.Select(obstacle => obstacle.Folder)
			.Concat(unread.SelectMany(folder => groups.FoldersWithFilesIn(folder.Path)))
			.SelectMany(groups.With)
			.ToHashSet(ModFiles.PathComparer);

		var others = folders.Where(folder => blocked.Contains(folder.Folder)).SelectMany(folder => folder.Files);

		return new RestorePlan(
			[.. folders.Where(folder => !blocked.Contains(folder.Folder))],
			[.. linked, .. WithOthers([.. obstacles.Select(obstacle => obstacle.Left)], others)],
			unlisted);
	}

	private static List<LeftFile> WithOthers(List<LeftFile> obstacles, IEnumerable<string> paths)
	{
		var named = obstacles.Select(left => left.Path).ToHashSet(ModFiles.PathComparer);

		return [.. obstacles, .. paths.Where(path => !named.Contains(path)).Select(path => new LeftFile(path, MessageCode.RestoreModLeft))];
	}

	private static FolderGroups Grouped(string root, List<FolderBackups> folders)
	{
		var groups = new FolderGroups(new ModFiles(root));

		foreach (var folder in folders)
			groups.Join([folder.Folder, .. folder.Files.Concat(folder.Covered).Concat(folder.WithoutBackup).SelectMany(groups.FoldersOf)]);

		return groups;
	}

	private static IEnumerable<LeftFile> ObstaclesIn(FolderBackups folder)
	{
		if (folder.List.IsDamaged || folder.List.ReadFailure is not null)
			return [new LeftFile(folder.List.Path, MessageCode.RestoreListUnusable)];

		if (folder.NeedsWriting && WriteAccess.ObstacleToFilesIn(folder.Folder) is not null)
			return folder.Files.DefaultIfEmpty(folder.Folder).Select(path => new LeftFile(path, MessageCode.RestoreFileHeld));

		var links = folder.BackedUp.Where(RealPath.IsLink).ToList();
		var renamed = folder.BackedUp.Except(links).Where(IsRenamed).ToList();

		return
		[
			.. folder.WithoutBackup.Select(path => new LeftFile(path, MessageCode.RestoreBackupMissing)),
			.. folder.Covered.Select(path => new LeftFile(path, MessageCode.FileNameTaken)),
			.. links.Select(path => new LeftFile(path, MessageCode.RestoreLinkLeft)),
			.. renamed.Select(path => new LeftFile(path, MessageCode.RestoreFileRenamed)),
			.. folder.Files.Except([.. links, .. renamed]).Where(IsHeld).Select(path => new LeftFile(path, MessageCode.RestoreFileHeld)),
		];
	}

	private static bool IsRenamed(string path) =>
		!File.Exists(path)
		&& Directory.EnumerateFiles(Path.GetDirectoryName(path)!).Any(file => IsDisabledNameOf(Path.GetFileName(path), Path.GetFileName(file)));

	private static bool IsDisabledNameOf(string name, string candidate) =>
		candidate.StartsWith(ModDiscovery.DisabledPrefix, StringComparison.OrdinalIgnoreCase)
		&& candidate[ModDiscovery.DisabledPrefix.Length..].TrimStart(Separators).Equals(name.TrimStart(Separators), StringComparison.OrdinalIgnoreCase);

	private static bool IsHeld(string path) =>
		new[] { path, path + BackupStore.Extension }.Where(File.Exists).Any(IsStuck);

	private static bool IsStuck(string path) =>
		OperatingSystem.IsWindows() && WriteAccess.IsOpenElsewhere(path) || WriteAccess.ObstacleToReplacing(path) is not null;
}
