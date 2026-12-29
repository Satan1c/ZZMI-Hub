using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed class FolderGroups
{
	private readonly string _root;
	private readonly HashSet<string> _iniFolders;
	private readonly ILookup<string, string> _foldersNaming;
	private readonly Dictionary<string, HashSet<string>> _mods = new(ModFiles.PathComparer);

	public FolderGroups(ModFiles files)
	{
		var inis = ModDiscovery.FindInis(files.Root, includeDisabled: true).ToLookup(FolderOf, ModFiles.PathComparer);

		_root = Path.TrimEndingDirectorySeparator(files.Root);
		_iniFolders = inis.Select(folder => folder.Key).ToHashSet(ModFiles.PathComparer);
		_foldersNaming = inis
			.SelectMany(folder => folder.SelectMany(ini => NamedIn(ini, files)).Select(path => (Path: files.BackedUpAs(path), Folder: folder.Key)))
			.ToLookup(named => named.Path, named => named.Folder, ModFiles.PathComparer);
	}

	public void Join(IEnumerable<string> folders)
	{
		var mod = folders.SelectMany(With).ToHashSet(ModFiles.PathComparer);

		foreach (var folder in mod)
			_mods[folder] = mod;
	}

	public HashSet<string> With(string folder) => _mods.GetValueOrDefault(folder) ?? new HashSet<string>([folder], ModFiles.PathComparer);

	public List<string> FoldersOf(string path) => [.. new[] { NearestIniFolder(path) }.OfType<string>(), .. _foldersNaming[path]];

	public List<string> FoldersWithFilesIn(string folder) =>
	[
		.. new[] { NearestIniFolder(folder) }.OfType<string>(),
		.. _foldersNaming.Where(named => UnreadableReach.IsWithin(folder, named.Key)).SelectMany(naming => naming),
	];

	private string? NearestIniFolder(string path)
	{
		for (var folder = FolderOf(path); folder.Length >= _root.Length; folder = FolderOf(folder))
		{
			if (_iniFolders.Contains(folder))
				return folder;
		}

		return null;
	}

	private static List<string> NamedIn(string ini, ModFiles files)
	{
		try
		{
			return NamedFiles.InResourcesAndIncludes(ini, files);
		}
		catch (Exception exception) when (NamedFiles.IsUnreadable(exception))
		{
			return [];
		}
	}

	private static string FolderOf(string path) => Path.GetDirectoryName(path) ?? "";
}
