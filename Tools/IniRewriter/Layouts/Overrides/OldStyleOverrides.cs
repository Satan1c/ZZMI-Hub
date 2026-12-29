using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static class OldStyleOverrides
{
	public static IEnumerable<IniSection> Unknown(LayoutRun run) =>
		run.Ini.OfKind(IniSectionKind.TextureOverride)
			.Where(s => !run.Known.Contains(s) && IniNodes.HasKey(s, "draw") && IniNodes.HasKey(s, "vb0")
				&& !DrawSite.IsCurrent(s));
}
