using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Gui.Themes.Install;

public static class ThemeChecksums
{
	public const string FileName = ".package.sha256";

	public static void Record(Theme theme, string checksum) =>
		File.WriteAllText(Path.Combine(theme.Folder!, FileName), checksum);

	public static Theme? Find(string themesFolder, string checksum) =>
		InstalledThemes.List(themesFolder).Themes.FirstOrDefault(theme => Recorded(theme) == checksum);

	private static string? Recorded(Theme theme) =>
		OptionalFile.ReadAllTextOrNull(Path.Combine(theme.Folder!, FileName))?.Trim();
}
