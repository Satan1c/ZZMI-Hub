using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal static class UnusedResources
{
	public static void Drop(SlotRun run, IEnumerable<string> released)
	{
		if (run.Ini.Namespace is not null)
			return;

		var used = UsedNames.In(run.Ini).ToHashSet(StringComparer.OrdinalIgnoreCase);

		var workspace = run.Mod.Workspace;
		workspace.NoteReadOfAll();

		foreach (var name in released.Distinct(StringComparer.OrdinalIgnoreCase).Where(n => !used.Contains(n) && !workspace.IsUsedOutside(run.Mod, n)))
		{
			if (run.Ini.Find(name) is { Kind: IniSectionKind.Resource } section)
			{
				run.Remove(section);
				run.Edited(section, MessageCode.Dropped, $"[{section.Name}]");
			}
		}
	}
}
