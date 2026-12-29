using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.IniRewriter.Rules;

public sealed class PruneRule(FixerIndex? index = null) : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var related = RelatedMods.Of(mod);

		var done = related.Take(related.IndexOf(mod)).Where(m => m.IsWritten && m.Ini.Namespace is null).Append(mod).ToList();
		while (done.Any(m => DeadSections.Sweep(m, step, related, index)))
		{
		}
	}
}
