using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Mods.Files;

internal static partial class HubNames
{
	public static bool IsReserved(string name)
	{
		// Windows ignores dots and spaces at the end of a file name.
		var counted = name.TrimEnd('.', ' ');

		return BackupSuffix.IsMatch(counted) || KeptSuffix.IsMatch(counted)
			|| counted.Equals(BackupList.FileName, StringComparison.OrdinalIgnoreCase)
			|| counted.Equals(BackupRestore.LegacyListName, StringComparison.OrdinalIgnoreCase);
	}

	public static bool IsBackup(string name) => BackupSuffix.Match(name) is { Success: true } suffix && !IsReserved(name[..suffix.Index]);

	[GeneratedRegex(@"\.back(\.[0-9]+)?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex BackupSuffix { get; }

	[GeneratedRegex(@"\.before-restore(\.[0-9]+)?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex KeptSuffix { get; }
}
