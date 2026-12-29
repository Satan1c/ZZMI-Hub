namespace ZZMI_Hub.Core.Files;

public static class AppFolders
{
	public const string HomeVariable = "ZZMI_HUB_HOME";
	private const string InstallationIdName = "installation-id";
	private const string ModLockName = "mods.lock";

	public static string Root => Environment.GetEnvironmentVariable(HomeVariable) is { Length: > 0 } home
		? home
		: Resolve(OperatingSystem.IsWindows(), Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

	public static string Settings => Path.Combine(Root, "settings.json");

	public static string Presets => Path.Combine(Root, "presets");

	public static string Themes => Path.Combine(Root, "themes");

	public static string Languages => Path.Combine(Root, "languages");

	public static string Data => Path.Combine(Root, "data");

	public static string Cache => Path.Combine(Root, "cache");

	public static string InstallationId => Path.Combine(Root, InstallationIdName);

	public static string ModLock => Path.Combine(Root, ModLockName);

	public static bool KeepsDownloads =>
		Directory.Exists(Root) && !HoldsOnlyFilesOfFixes();

	public static string Resolve(bool windows, string? xdgDataHome, string localAppData, string userHome) =>
		windows ? Path.Combine(localAppData, "ZZMI-Hub")
		// On macOS, .NET would return ~/Library/Application Support instead.
		: Path.Combine(string.IsNullOrEmpty(xdgDataHome) ? Path.Combine(userHome, ".local", "share") : xdgDataHome, "zzmi-hub");

	private static bool HoldsOnlyFilesOfFixes() => Directory.GetFileSystemEntries(Root) is [_, ..] entries && entries.All(IsOfFixes);

	private static bool IsOfFixes(string path) =>
		Path.GetFileName(path) is var name && (name == ModLockName || name.StartsWith(InstallationIdName, StringComparison.Ordinal));
}
