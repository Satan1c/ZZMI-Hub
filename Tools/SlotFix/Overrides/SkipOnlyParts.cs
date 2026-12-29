using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal static class SkipOnlyParts
{
	private static readonly string[] Keys = ["hash", "match_first_index", "match_index_count", "match_priority", "handling"];

	public static bool Is(IniSection section) =>
		string.Equals(IniNodes.TopLevel(section, "handling"), "skip", StringComparison.OrdinalIgnoreCase) && IniNodes.OnlyHasKeys(section, Keys);
}
