namespace ZZMI_Hub.Gui.ViewModels.Wording;

internal static class Paths
{
	public static string Relative(string root, string path)
	{
		var folder = File.Exists(root) ? Path.GetDirectoryName(Path.GetFullPath(root))! : Path.GetFullPath(root);
		return Path.GetRelativePath(folder, path);
	}

	public static string Join(params string?[] parts) => string.Join(", ", parts.Where(p => !string.IsNullOrEmpty(p)));
}
