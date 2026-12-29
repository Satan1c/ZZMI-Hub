namespace ZZMI_Hub.Core.Mods.Workspace;

public static class ModDiscovery
{
	private static readonly HashSet<string> NotMods = new(["d3dx.ini", "d3dx_user.ini", "desktop.ini"], StringComparer.OrdinalIgnoreCase);
	internal const string DisabledPrefix = "DISABLED";
	private const string BackupPrefix = "DISABLED_BACKUP_";

	public static IEnumerable<string> FindInis(string root, bool includeDisabled) => Find(root, includeDisabled).Inis;

	public static (IReadOnlyList<string> Inis, IReadOnlyList<string> UnreadFolders) Find(string root, bool includeDisabled)
	{
		using var scan = new IniScan(root);
		var inis = new List<string>();
		while (scan.MoveNext())
			inis.Add(scan.Current);

		return (Wanted(inis.Where(path => !NotMods.Contains(Path.GetFileName(path)))), Wanted(scan.Unopened));

		List<string> Wanted(IEnumerable<string> paths) =>
			[.. paths.Where(path => includeDisabled || !IsDisabled(root, path)).Order(StringComparer.OrdinalIgnoreCase)];
	}

	public static IEnumerable<string> FindDisabled(string root) =>
		FindInis(root, includeDisabled: true)
			.Where(path => IsDisabled(root, path) && !Path.GetFileName(path).StartsWith(BackupPrefix, StringComparison.OrdinalIgnoreCase));

	public static bool IsDisabled(string root, string path) =>
		Segments(root, path).Any(s => s.StartsWith(DisabledPrefix, StringComparison.OrdinalIgnoreCase));

	private static string[] Segments(string root, string path) =>
		Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
}
