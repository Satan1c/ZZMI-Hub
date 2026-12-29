using System.IO.Enumeration;

namespace ZZMI_Hub.Core.Packs;

public static class PackLinks
{
	public static string? Find(string folder)
	{
		var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 };
		var links = new FileSystemEnumerable<string>(
			folder, (ref FileSystemEntry entry) => Path.GetRelativePath(folder, entry.ToFullPath()), options)
		{
			ShouldIncludePredicate = (ref FileSystemEntry entry) => IsLink(entry.Attributes),
			ShouldRecursePredicate = (ref FileSystemEntry entry) => !IsLink(entry.Attributes),
		};

		return links.FirstOrDefault();
	}

	public static bool Crosses(string root, string path)
	{
		var trimmed = Path.TrimEndingDirectorySeparator(root);
		for (var current = path; current != trimmed;)
		{
			if (IsLink(File.GetAttributes(current)))
				return true;

			current = Path.GetDirectoryName(current)!;
		}

		return false;
	}

	private static bool IsLink(FileAttributes attributes) => attributes.HasFlag(FileAttributes.ReparsePoint);
}
