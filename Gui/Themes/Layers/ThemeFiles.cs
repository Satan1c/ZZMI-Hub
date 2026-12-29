using ZZMI_Hub.Core.Packs;

namespace ZZMI_Hub.Gui.Themes.Layers;

public static class ThemeFiles
{
	public static string? Find(string? folder, string file)
	{
		// A JSON string can contain a null character, and Path throws on it.
		if (folder is null || file.Contains('\0'))
			return null;

		var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
		var path = Path.GetFullPath(Path.Combine(root, file));
		var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
		return path.StartsWith(root, comparison) && File.Exists(path) && !PackLinks.Crosses(root, path)
			? path
			: null;
	}
}
