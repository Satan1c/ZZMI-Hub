namespace ZZMI_Hub.Tests.App;

internal static class Link
{
	private const int PrivilegeNotHeld = unchecked((int)0x80070522);

	public static void ToFile(string path, string target) => Create(File.CreateSymbolicLink, path, target);

	public static void ToFolder(string path, string target) => Create(Directory.CreateSymbolicLink, path, target);

	private static void Create(Func<string, string, FileSystemInfo> create, string path, string target)
	{
		try
		{
			// Windows cannot follow a link whose target has forward slashes.
			create(path, target.Replace('/', Path.DirectorySeparatorChar));
		}
		catch (IOException exception) when (exception.HResult == PrivilegeNotHeld)
		{
			Assert.Skip("This user has no privilege to make links.");
		}
	}
}
