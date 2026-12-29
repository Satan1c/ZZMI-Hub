namespace ZZMI_Hub.Core.Mods.Files;

internal sealed record FolderBackups(string Folder, IReadOnlyList<string> BackedUp, int UnlistedBackups, BackupList List)
{
	public string LegacyList => Path.Combine(Folder, BackupRestore.LegacyListName);

	public IReadOnlyList<string> Added { get; } =
	[
		.. List.CreatedNames
			.Select(name => Path.Combine(Folder, name))
			.Where(File.Exists)
			.Except(BackedUp, ModFiles.PathComparer),
	];

	public IReadOnlyList<string> WithoutBackup { get; } =
	[
		.. List.ChangedWithoutBackup
			.Select(name => Path.Combine(Folder, name))
			.Except(BackedUp, ModFiles.PathComparer),
	];

	public IReadOnlyList<string> Covered { get; } =
	[
		.. List.ChangedNames
			.Select(name => Path.Combine(Folder, name))
			.Where(path => Directory.Exists(path) && BackupStore.HasBackup(path)),
	];

	public IEnumerable<string> Files => BackedUp.Concat(Added);

	public bool NeedsWriting => Files.Any() || List.EndsWithRestore || File.Exists(LegacyList);

	public static FolderBackups In(string folder, Lazy<InstallationId> installation)
	{
		var list = BackupList.Open(folder, installation);
		var listed = list.Names.ToHashSet(ModFiles.PathComparer);
		var backedUp = BackupFolders.BackedUpIn(folder).ToLookup(path => listed.Contains(Path.GetFileName(path)));

		return new FolderBackups(folder, [.. backedUp[true]], backedUp[false].Count(), list);
	}
}
