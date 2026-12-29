using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.ComponentSplitter;

public static class ComponentSplitterExtensions
{
	public static IEnumerable<ModContext> SplitComponents(this IEnumerable<ModContext> mods, FixerIndex index) =>
		mods.Then(new ComponentSplitStep(index));
}
