using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.Shared.Ini.Unused;

public static class EmptyTails
{
	public static void Trim(ScopedEntry line)
	{
		foreach (var scope in line.Scope)
		{
			var branches = scope.Block.Branches;
			while (branches.Count > 1 && !IniQueryExtensions.HasEntries(branches[^1].Body))
				branches.RemoveAt(branches.Count - 1);
		}
	}
}
