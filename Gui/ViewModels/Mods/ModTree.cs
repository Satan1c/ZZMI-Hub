namespace ZZMI_Hub.Gui.ViewModels.Mods;

public static class ModTree
{
	public static IReadOnlyList<ModNode> Build(IEnumerable<string> paths)
	{
		var root = new Folder("");
		foreach (var path in paths)
			root.Add(path, path.Split(Path.DirectorySeparatorChar), 0);

		return Rows(root);
	}

	private static List<ModNode> Rows(Folder folder)
	{
		List<ModNode> rows =
		[
			.. folder.Files.Select(file => new ModNode(Path.GetFileNameWithoutExtension(file), file)),
			.. folder.Folders.Values.Select(Row),
		];

		rows.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

		return rows;
	}

	private static ModNode Row(Folder folder)
	{
		var (name, last) = Collapse(folder);

		if (folder.Count == 1)
			return new ModNode(name, last.Files[0]);

		var isCategory = last == folder && last.Files.Count == 0;
		return new ModNode(name, Rows(last), isExpanded: isCategory);
	}

	private static (string Name, Folder Last) Collapse(Folder folder)
	{
		var name = folder.Name;
		while (folder.Files.Count == 0 && folder.Folders.Count == 1)
		{
			folder = folder.Folders.Values.Single();
			name += "/" + folder.Name;
		}

		return (name, folder);
	}

	private sealed class Folder(string name)
	{
		public string Name { get; } = name;

		public List<string> Files { get; } = [];

		public Dictionary<string, Folder> Folders { get; } = [];

		public int Count => Files.Count + Folders.Values.Sum(f => f.Count);

		public void Add(string path, string[] segments, int index)
		{
			if (index == segments.Length - 1)
			{
				Files.Add(path);
				return;
			}

			if (!Folders.TryGetValue(segments[index], out var child))
				Folders[segments[index]] = child = new Folder(segments[index]);

			child.Add(path, segments, index + 1);
		}
	}
}
