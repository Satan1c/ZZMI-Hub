using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Files;

public static class SafePath
{
	public static string Join(string root, string relative) =>
		TryJoin(root, relative) ?? throw new MessageException(MessageCode.LspOutsideFolder, relative, root);

	public static string? TryJoin(string root, string relative)
	{
		var folder = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
		var full = Path.GetFullPath(Path.Combine(folder, relative));

		return full.StartsWith(folder, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
			? full
			: null;
	}
}
