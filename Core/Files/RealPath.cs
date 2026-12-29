namespace ZZMI_Hub.Core.Files;

public static class RealPath
{
	private const int MaxLinks = 40;
	private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

	public static string Of(string path)
	{
		var full = Path.GetFullPath(path);
		var current = Path.GetPathRoot(full)!;
		var rest = new Stack<string>(LastPartFirst(full, current));

		// .NET resolves a link only in the last part of a path, so every part is checked.
		for (var links = 0; rest.TryPop(out var part);)
		{
			var next = part == ".." ? Path.GetDirectoryName(current) ?? current : Path.Combine(current, part);
			if (new FileInfo(next).LinkTarget is not { } target)
			{
				current = next;
				continue;
			}

			if (++links > MaxLinks)
				throw new IOException($"{path} leads through too many links.");

			var root = Path.GetPathRoot(target)!;
			if (root.Length > 0)
				current = Path.GetFullPath(root);

			foreach (var step in LastPartFirst(target, root))
				rest.Push(step);
		}

		return current;
	}

	public static string? Within(string folder, string path)
	{
		var root = Of(folder);

		return SafePath.TryJoin(root, Of(path)) is { } real ? Path.Combine(folder, Path.GetRelativePath(root, real)) : null;
	}

	public static bool HasNoLinkBelow(string folder, string path) =>
		Of(path) == Path.Combine(Of(folder), Path.GetRelativePath(folder, path));

	public static bool IsLink(string path) => new FileInfo(path).LinkTarget is not null;

	private static IEnumerable<string> LastPartFirst(string path, string root) =>
		path[root.Length..].Split(Separators, StringSplitOptions.RemoveEmptyEntries).Where(part => part != ".").Reverse();
}
