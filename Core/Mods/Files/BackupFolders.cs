using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Core.Mods.Files;

internal static class BackupFolders
{
	public static IReadOnlyList<string> Within(string root, List<(string Path, Message Problem)> unread)
	{
		var folders = new List<string>();
		DepthFirst.Run(root, Open);

		return folders;

		IEnumerable<string> Open(string folder)
		{
			try
			{
				var inner = InnerOf(folder);
				folders.Add(folder);

				return inner;
			}
			catch (Exception exception) when (folder != root && exception is (IOException or UnauthorizedAccessException))
			{
				unread.Add((folder, Message.Of(MessageCode.FolderLeftOut, folder).Because(Message.From(exception))));
				return [];
			}
		}
	}

	public static List<LeftFile> LinkedElsewhere(string root, IEnumerable<string> folders, Lazy<InstallationId> installation)
	{
		var realRoot = RealPath.Of(root);

		return
		[
			.. folders.SelectMany(Directory.EnumerateDirectories)
				.Where(inner => RealPath.IsLink(inner) && !UnreadableReach.IsWithin(realRoot, RealPath.Of(inner)))
				.Select(link => new LeftFile(link, HasRecord(link, installation) ? MessageCode.LinkedFolderLeft : MessageCode.LinkedFolderSkipped)),
		];
	}

	private static bool HasRecord(string folder, Lazy<InstallationId> installation) =>
		BackupList.Open(folder, installation) is { ReadFailure: not null } or { EndsWithRestore: true };

	private static List<string> InnerOf(string folder) => [.. Directory.EnumerateDirectories(folder).Where(inner => !RealPath.IsLink(inner))];

	public static List<string> BackedUpIn(string folder) =>
	[
		.. Directory.EnumerateFiles(folder, "*" + BackupStore.Extension)
			.Where(back => HubNames.IsBackup(Path.GetFileName(back)) && !RealPath.IsLink(back))
			.Select(back => back[..^BackupStore.Extension.Length])
			.Where(path => !Directory.Exists(path)),
	];
}
