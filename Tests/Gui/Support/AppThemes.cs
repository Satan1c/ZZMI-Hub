using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class AppThemes
{
	private static readonly Lazy<ThemeFolder> Installed = new(InstallShipped);

	public static readonly IReadOnlyList<string> Shipped =
		[.. Directory.GetDirectories(ThemeFolder.Shipped).Select(folder => Path.GetFileName(folder)!).Order(StringComparer.Ordinal)];

	public static ThemeFolder Folder => Installed.Value;

	private static ThemeFolder InstallShipped()
	{
		var themes = new ThemeFolder(AppFolders.Themes);

		foreach (var file in Directory.GetFiles(ThemeFolder.Shipped, "*", SearchOption.AllDirectories))
		{
			var target = themes.PathOf(Path.GetRelativePath(ThemeFolder.Shipped, file));
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			File.Copy(file, target, overwrite: true);
		}

		return themes;
	}
}
