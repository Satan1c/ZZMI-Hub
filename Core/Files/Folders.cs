namespace ZZMI_Hub.Core.Files;

public static class Folders
{
	public static bool IsWritable(string folder)
	{
		var probe = Path.Combine(folder, ".zzmi-hub-" + Path.GetRandomFileName());

		try
		{
			File.WriteAllBytes(probe, []);
			File.Delete(probe);

			return true;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return false;
		}
	}

	public static void DeleteTree(string folder)
	{
		if (new DirectoryInfo(folder).LinkTarget is null)
			ClearAttributes(folder);

		Directory.Delete(folder, recursive: true);
	}

	private static void ClearAttributes(string folder)
	{
		var options = new EnumerationOptions
		{
			RecurseSubdirectories = true,
			AttributesToSkip = FileAttributes.ReparsePoint,
		};

		// Git makes its object files read-only, and Windows refuses to delete read-only files.
		foreach (var file in Directory.EnumerateFiles(folder, "*", options))
			File.SetAttributes(file, FileAttributes.Normal);
	}
}
