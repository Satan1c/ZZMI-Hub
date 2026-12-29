using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.Shared.Identification.Parts;

public static class HiddenMatches
{
	public static bool IsHidden(ModContext mod, ModFingerprint fingerprint, ComponentMatch component)
	{
		var overrides = mod.Analysis.Overrides;
		var parts = fingerprint.For(component).Select(o => o.Override).Where(o => ComponentBlend.Of(overrides, o) is not null).ToList();

		var drawing = parts.Where(part => !DrawsNothing(mod, part)).ToList();

		return parts.Count > 0 && (drawing.Count == 0 || HiddenParts.AllHidden(mod, drawing));
	}

	private static bool DrawsNothing(ModContext mod, OverrideInfo part) =>
		!part.InSlot("ib").Any()
		&& part.Draws.All(draw => draw.Kind == DrawKind.Vertices)
		&& BlendCoverage.CoversOwned(mod, part);
}
