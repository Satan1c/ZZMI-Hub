using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Lines;

public sealed class SpacingRule : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var rebuilt = mod.Ini.Walk().Count(scoped => scoped.Entry.NormaliseSpacing());

		if (rebuilt > 0)
			mod.IniEdited(step, null, MessageCode.SpacingNormalised, rebuilt);
	}
}
