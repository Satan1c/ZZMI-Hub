using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Tools.DhashFilter.Calls;

internal static class ListNames
{
	public static string Local(string name)
	{
		var (prefix, rest) = IniSectionKinds.Split(name);

		return prefix + rest[(rest.LastIndexOf('\\') + 1)..];
	}

	public static IEnumerable<ModContext> ModsWithPathOf(ModWorkspace workspace, string name)
	{
		var (_, rest) = IniSectionKinds.Split(name);
		var last = rest.LastIndexOf('\\');

		return last > 0 && rest.StartsWith('\\')
			? workspace.PathEndings.Find(rest[..last]).Where(mod => mod.Namespace is null)
			: [];
	}
}
