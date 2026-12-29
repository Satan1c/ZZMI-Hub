namespace ZZMI_Hub.Core.Files;

public static class HardLink
{
	public static void Create(string path, string target) =>
		// On Windows, .NET puts \\?\ before both paths, which then allows no / and no .. in them.
		File.CreateHardLink(Path.GetFullPath(path), Path.GetFullPath(target));
}
