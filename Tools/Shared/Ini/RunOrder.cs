using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.Shared.Ini;

public static class RunOrder
{
	public static IEnumerable<IniSection> Of(IEnumerable<IniSection> overrides) =>
		overrides.OrderBy(s => s.IntSetting("match_priority") ?? 0).ThenBy(s => s.Name, StringComparer.Ordinal);
}
