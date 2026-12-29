using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static class BlendSkips
{
	public static IniSection? Add(ModContext mod, IReadOnlyCollection<IniSection> blends, string? condition)
	{
		if (blends.Count == 0 || blends.SelectMany(mod.Analysis.Expand).Any(e => ComponentBlend.IsSkip(e.Entry) && !SkinningPasses.HoldsSkip(e)))
			return null;

		var blend = blends.First();

		if (condition is null)
			blend.Set("handling", "skip", after: "hash");
		else
			IniNodes.AddToEnd(blend.Body, [IniNodes.If(condition, [new IniEntry("handling", "skip")])]);

		return blend;
	}
}
