using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.Shared.Ini.Unused;

public static class DeadSections
{
	public static bool Sweep(ModContext mod, string step, List<ModContext> related, FixerIndex? index = null)
	{
		var commentedOut = new List<IniSection>();
		var swept = false;

		while (SweepOnce(mod, step, related, commentedOut, index))
			swept = true;

		CommentedSections.Apply(mod.Ini, commentedOut, UnusedResourceNote.Text);

		return swept;
	}

	private static bool SweepOnce(ModContext mod, string step, List<ModContext> related, List<IniSection> commentedOut, FixerIndex? index)
	{
		var references = new NameReferences(related, commentedOut.ToHashSet());
		var effectless = EffectlessSections.Remove(mod, step, references, index);

		return effectless || UnusedResources.Sweep(mod, step, references, commentedOut);
	}
}
