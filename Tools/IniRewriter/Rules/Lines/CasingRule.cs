using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Lines;

public sealed class CasingRule : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var respelled = 0;
		foreach (var scoped in mod.Ini.Walk())
		{
			var canonical = KeyNames.Canonical(scoped.Entry.Key);
			if (canonical == scoped.Entry.Key)
				continue;

			scoped.Entry.Respell(canonical);
			respelled++;
		}

		if (respelled > 0)
			mod.IniEdited(step, null, MessageCode.KeysRespelled, respelled);
	}
}
