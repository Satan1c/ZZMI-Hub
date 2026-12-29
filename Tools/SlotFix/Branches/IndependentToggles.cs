using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.SlotFix.Skin;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal static class IndependentToggles
{
	public static bool Is(ListedTexture texture, IEnumerable<SkinSite> sites)
	{
		var used = sites.SelectMany(s => s.Branches).SelectMany(b => IniVariables.Names(b.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);

		return !texture.Paths.SelectMany(IniVariables.Names).Any(used.Contains);
	}
}
