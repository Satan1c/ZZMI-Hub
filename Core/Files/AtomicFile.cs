namespace ZZMI_Hub.Core.Files;

public static class AtomicFile
{
	private const string TemporarySuffix = ".tmp";
	private const int UniqueLength = 8;

	public static void Write(string path, Action<string> write)
	{
		var temporary = Stage(path, write);

		try
		{
			Replace(temporary, path);
		}
		catch
		{
			Discard(temporary);
			throw;
		}
	}

	public static string Stage(string path, Action<string> write)
	{
		var target = Target(path);
		var temporary = $"{target}.{Guid.NewGuid().ToString("N")[..UniqueLength]}{TemporarySuffix}";

		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			write(temporary);
		}
		catch
		{
			Discard(temporary);
			throw;
		}

		return temporary;
	}

	public static void Replace(string temporary, string path)
	{
		var target = Target(path);

		ClearReadOnly(target);
		File.Move(temporary, target, overwrite: true);

		// On Unix, a move between two hard links of one file does nothing and leaves both.
		File.Delete(temporary);
	}

	public static void Delete(string path)
	{
		ClearReadOnly(path);
		File.Delete(path);
	}

	public static void Discard(string temporary)
	{
		try
		{
			Delete(temporary);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// Ignored: an exception here would hide the error that made the caller discard the file.
		}
	}

	private static void ClearReadOnly(string path)
	{
		// Windows refuses to replace or delete a read-only file.
		if (OperatingSystem.IsWindows() && File.Exists(path))
			File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
	}

	public static string Target(string path)
	{
		var full = Path.GetFullPath(path);

		return RealPath.IsLink(full) ? RealPath.Of(full) : full;
	}
}
