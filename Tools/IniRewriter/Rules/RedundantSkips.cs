using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Skips;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Rules;

public sealed class RedundantSkips(FixerIndex? index = null, bool removeSections = true) : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		Pruning.Drop(mod, step, index, removeSections);
		new SkipMoves(mod, step, index, new SkipRemoval(mod, step, removeSections)).Apply();
	}
}
