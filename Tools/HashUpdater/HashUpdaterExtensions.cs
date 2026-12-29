using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.HashUpdater;

public static class HashUpdaterExtensions
{
	public static IEnumerable<ModContext> UpdateHashes(this IEnumerable<ModContext> mods, FixerIndex index) =>
		mods.Then(new HashUpdateStep(index));
}
