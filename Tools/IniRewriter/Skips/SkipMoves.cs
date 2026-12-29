using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Skips;

internal sealed class SkipMoves(ModContext mod, string step, FixerIndex? index, SkipRemoval removal)
{
	public void Apply()
	{
		var held = new HeldSections(mod);
		var whole = new WholeSkips(mod, step, index, removal, held);
		var parts = new PartSkips(mod, step, index, removal, held);

		foreach (var component in SkipComponents.Find(mod, index))
		{
			if (!whole.TryMove(component))
				parts.Move(component);
		}
	}
}
