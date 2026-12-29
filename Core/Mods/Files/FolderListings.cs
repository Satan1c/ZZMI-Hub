using System.Collections.Concurrent;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed class FolderListings
{
	private readonly ConcurrentDictionary<string, Lazy<HashSet<string>?>> _names = new(StringComparer.Ordinal);

	public string MatchCase(string fullPath)
	{
		var current = Path.GetPathRoot(fullPath)!;
		foreach (var segment in fullPath[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
			current = Path.Combine(current, SpellingIn(current, segment));

		return current;
	}

	public void Forget(string path)
	{
		var folder = Path.GetDirectoryName(path);

		foreach (var listed in _names.Keys.Where(name => ModFiles.PathComparer.Equals(name, folder)).ToList())
			_names.TryRemove(listed, out _);
	}

	public void Clear() => _names.Clear();

	private string SpellingIn(string folder, string name) =>
		NamesIn(folder) is { } names && names.TryGetValue(name, out var existing) ? existing : name;

	private HashSet<string>? NamesIn(string folder) =>
		_names.GetOrAdd(folder, static folder => new Lazy<HashSet<string>?>(() => Directory.Exists(folder) ? Read(folder) : null)).Value;

	private static HashSet<string> Read(string folder) =>
		new(Directory.EnumerateFileSystemEntries(folder).Select(entry => Path.GetFileName(entry)), StringComparer.OrdinalIgnoreCase);
}
