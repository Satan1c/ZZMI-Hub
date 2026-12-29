using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public static class ModSelection
{
	public static IReadOnlyList<ModContext> Choose(ModWorkspace workspace, IReadOnlyCollection<string>? names, List<Message> notes)
	{
		notes.AddRange(LeftOut(workspace));

		if (names is null)
		{
			notes.Add(Message.Of(MessageCode.IniFilesFound, workspace.Mods.Count, workspace.Root));
			return workspace.Mods;
		}

		var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
		var wanted = names.Select(Normalize).ToHashSet(comparer);

		foreach (var mod in workspace.Mods)
			mod.Chosen = wanted.Remove(Normalize(mod.Name));

		var chosen = workspace.Mods.Where(mod => mod.Chosen).ToList();
		notes.Add(Message.Of(MessageCode.IniFilesChosen, chosen.Count, workspace.Mods.Count, workspace.Root));
		notes.AddRange(wanted.Order(comparer).Select(name => Message.Of(MessageCode.ModNotFound, name)));

		return chosen;
	}

	public static IEnumerable<Message> LeftOut(ModWorkspace workspace) =>
		workspace.UnreadFolders.Select(folder => Message.Of(MessageCode.FolderLeftOut, folder));

	private static string Normalize(string name) => name.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
}
