using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.LodOverrides;

public static class LodOverridesExtensions
{
	public static IEnumerable<ModContext> AddLods(this IEnumerable<ModContext> mods, FixerIndex index, bool separateInis = false) =>
		mods.Then(new LodStep(index, separateInis));
}
