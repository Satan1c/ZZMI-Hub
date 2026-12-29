using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Textures.Slots;

namespace ZZMI_Hub.Tools.SlotFix.Glow;

internal static class Register7
{
	private const string Key = "ps-t7";

	public static bool IsAt(IniEntry entry) => entry.Key.Equals(Key, StringComparison.OrdinalIgnoreCase);

	public static Register7Verdict? Of(SlotRun run, string resource)
	{
		if (run.Samples.LookForSlots(resource) is not { } look)
			return null;

		return run.Blacks.Is(resource) ? Register7Verdict.Glow : Rules.Register7(look.Header, look.Features);
	}
}
