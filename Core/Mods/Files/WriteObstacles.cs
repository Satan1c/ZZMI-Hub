using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed class WriteObstacles(ModFiles files, BackupStore backups)
{
	private readonly Dictionary<string, Message?> _folders = new(ModFiles.PathComparer);

	public Message? At(string path)
	{
		if (backups.ObstacleTo(files.BackedUpAs(path)) is { } unusable)
			return unusable;

		if (TakenNameFor(path) is { } taken)
			return Message.Of(MessageCode.FileNameTaken, taken);

		var target = AtomicFile.Target(path);

		return WriteAccess.ObstacleToReplacing(target) ?? ObstacleIn(Path.GetDirectoryName(target)!);
	}

	private string? TakenNameFor(string path)
	{
		if (IsTaken(path))
			return path;

		var back = files.BackedUpAs(path) + BackupStore.Extension;

		return backups.KeepsOriginals && File.Exists(path) && (RealPath.IsLink(back) || IsTaken(back)) ? back : null;
	}

	private static bool IsTaken(string path) => Path.Exists(path) && !File.Exists(RealPath.Of(path));

	private Message? ObstacleIn(string folder)
	{
		if (backups.HasRehearsedIn(folder))
			return null;

		while (!Path.Exists(folder))
			folder = Path.GetDirectoryName(folder)!;

		if (!_folders.TryGetValue(folder, out var obstacle))
			_folders[folder] = obstacle = WriteAccess.ObstacleToFilesIn(folder);

		return obstacle;
	}
}
