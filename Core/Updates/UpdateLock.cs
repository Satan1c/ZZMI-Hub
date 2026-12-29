namespace ZZMI_Hub.Core.Updates;

internal static class UpdateLock
{
	private static readonly FileOptions Options = OperatingSystem.IsWindows() ? FileOptions.DeleteOnClose : FileOptions.None;

	public static FileStream Take(ProgramFiles files)
	{
		try
		{
			return Open(files.Lock, FileMode.OpenOrCreate, FileAccess.ReadWrite);
		}
		// Outside Windows, a file that can only be read, such as one of root, can be locked too.
		catch (UnauthorizedAccessException) when (!OperatingSystem.IsWindows() && File.Exists(files.Lock))
		{
			return TakeUnwritable(files.Lock);
		}
	}

	private static FileStream TakeUnwritable(string path)
	{
		var held = Open(path, FileMode.Open, FileAccess.Read);
		if (IsExclusive(path))
			return held;

		held.Dispose();
		throw new UnauthorizedAccessException($"The file system does not lock {path}, which this user cannot write.");
	}

	private static bool IsExclusive(string path)
	{
		try
		{
			// Some network drives lock only files that are open for writing, and .NET then reports no error.
			Open(path, FileMode.Open, FileAccess.Read).Dispose();

			return false;
		}
		catch (IOException)
		{
			return true;
		}
	}

	private static FileStream Open(string path, FileMode mode, FileAccess access) => new(path, new FileStreamOptions
	{
		Mode = mode,
		Access = access,
		Share = FileShare.None,
		// Outside Windows, a copy could lock the deleted file while another one locks a new one.
		Options = Options,
	});
}
