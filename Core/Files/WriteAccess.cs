using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Files;

public static class WriteAccess
{
	private const int PermissionDenied = 13;

	public static Message? FailureOf(string path, Action write)
	{
		try
		{
			write();
			return null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return Message.Of(MessageCode.CouldNotWrite, path).Because(Message.From(exception));
		}
	}

	public static Message? ObstacleToReplacing(string path) =>
		!File.Exists(path) || OperatingSystem.IsWindows() && new FileInfo(path).IsReadOnly ? null : FailureOf(path, () => OpenUnlessReadOnly(path));

	public static Message? ObstacleToFilesIn(string folder)
	{
		var probe = Path.Combine(folder, Path.GetRandomFileName());

		return FailureOf(folder, () => Open(probe, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Options = FileOptions.DeleteOnClose }));
	}

	public static bool IsOpenElsewhere(string path) => FailureOf(path, () => Open(path, new FileStreamOptions { Share = FileShare.None })) is not null;

	private static void OpenUnlessReadOnly(string path)
	{
		try
		{
			Open(path, new FileStreamOptions { Access = FileAccess.Write, Share = OperatingSystem.IsWindows() ? FileShare.None : FileShare.ReadWrite | FileShare.Delete });
		}
		catch (UnauthorizedAccessException exception) when (exception.InnerException?.HResult == PermissionDenied)
		{
			// A read-only file cannot be opened for writing, but it can be replaced. A locked one gives another error.
		}
	}

	private static void Open(string path, FileStreamOptions options) => new FileStream(path, options).Dispose();
}
