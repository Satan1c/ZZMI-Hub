namespace ZZMI_Hub.Core.Lsp.Runtime;

internal static class PathVariable
{
	public static bool Contains(string? value, string folder, bool windows) =>
		(value ?? "").Split(Separator(windows), StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Any(entry => Same(entry, folder, windows));

	public static string? WithFolder(string? current, string folder)
	{
		if (Contains(current, folder, windows: true))
			return null;

		return string.IsNullOrEmpty(current) ? folder : current.TrimEnd(';') + ";" + folder;
	}

	private static char Separator(bool windows) => windows ? ';' : ':';

	private static bool Same(string entry, string folder, bool windows) => string.Equals(
		Trimmed(windows ? Environment.ExpandEnvironmentVariables(entry) : entry), Trimmed(folder),
		windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

	private static string Trimmed(string path) => path.Length > 1 ? path.TrimEnd('\\', '/') : path;
}
