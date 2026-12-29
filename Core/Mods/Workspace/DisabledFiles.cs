using ZZMI_Hub.Core.Mods.Files;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal sealed class DisabledFiles(ModWorkspace workspace)
{
	private readonly Lazy<HashSet<string>> _files = new(() => Read(workspace));

	public bool Contains(string path) => _files.Value.Contains(path);

	private static HashSet<string> Read(ModWorkspace workspace)
	{
		var opened = workspace.Mods.Select(mod => mod.IniPath).ToHashSet(ModFiles.PathComparer);

		return ModDiscovery.FindDisabled(workspace.Root)
			.Where(ini => !opened.Contains(ini))
			.SelectMany(ini => FilesOf(ini, workspace.Files))
			.ToHashSet(ModFiles.PathComparer);
	}

	private static List<string> FilesOf(string iniPath, ModFiles files)
	{
		try
		{
			return NamedFiles.InResources(iniPath, files);
		}
		catch (Exception exception) when (NamedFiles.IsUnreadable(exception))
		{
			// Ignored: an unreadable disabled .ini must not stop the repair of the enabled ones.
			return [];
		}
	}
}
