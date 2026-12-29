using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public static class ModGroups
{
	public static List<ModContext> Of(ModContext mod) =>
		[mod, .. mod.Workspace.Folders.Directly(mod.Directory).Where(other => other != mod && Together(mod, other))];

	private static bool Together(ModContext a, ModContext b) =>
		a.Ini.Namespace is null || b.Ini.Namespace is null || string.Equals(a.Ini.Namespace, b.Ini.Namespace, StringComparison.OrdinalIgnoreCase);
}
