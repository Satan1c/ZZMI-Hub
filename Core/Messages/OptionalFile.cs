namespace ZZMI_Hub.Core.Messages;

public static class OptionalFile
{
	public static string? ReadAllTextOrNull(string path)
	{
		try
		{
			return File.ReadAllText(path);
		}
		catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
		{
			return null;
		}
	}
}
