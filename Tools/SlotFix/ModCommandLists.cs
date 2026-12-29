using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Tools.SlotFix;

internal static class ModCommandLists
{
	public static IniSection? Find(SlotRun run, string name) =>
		run.Mod.ResolveSection(name)?.Section ?? Siblings(run.Mod).Select(ini => ini.Find(name)).FirstOrDefault(section => section is not null);

	public static IEnumerable<IniDocument> Siblings(ModContext mod) => SiblingMods(mod).Select(other => other.Ini);

	public static List<ModContext> Mods(ModContext mod) => [mod, .. SiblingMods(mod)];

	private static IEnumerable<ModContext> SiblingMods(ModContext mod) =>
		mod.Workspace.Folders.Within(mod.Directory).Where(other => other != mod && IsEnabledInside(mod, other.IniPath));

	private static bool IsEnabledInside(ModContext mod, string path) =>
		!Path.GetRelativePath(mod.Directory, path).StartsWith("..", StringComparison.Ordinal)
		&& !ModDiscovery.IsDisabled(mod.Workspace.Root, path);
}
