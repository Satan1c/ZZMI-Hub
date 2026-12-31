using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class AppThemes
{
	private static readonly Lazy<ThemeFolder> Installed = new(Install);

	public static readonly IReadOnlyList<string> Shipped =
		[.. Directory.GetDirectories(ThemeFolder.Shipped).Select(folder => Path.GetFileName(folder)!).Order(StringComparer.Ordinal)];

	public static ThemeFolder Folder => Installed.Value;

	// Tests share this folder and run in parallel:
	// every theme is written before the first window reads it, and never again.
	private static ThemeFolder Install()
	{
		var themes = new ThemeFolder(AppFolders.Themes);
		CopyShipped(themes);
		HostileTheme.AddAll(themes);

		return themes;
	}

	private static void CopyShipped(ThemeFolder themes)
	{
		foreach (var file in Directory.GetFiles(ThemeFolder.Shipped, "*", SearchOption.AllDirectories))
		{
			var target = themes.PathOf(Path.GetRelativePath(ThemeFolder.Shipped, file));
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			File.Copy(file, target, overwrite: true);
		}
	}
}
