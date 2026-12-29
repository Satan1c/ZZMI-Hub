using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Ini;

public static class SharedHashPriority
{
	public static void Apply(ModContext mod, FixerIndex index, string step)
	{
		foreach (var section in mod.Ini.OfKind(IniSectionKind.TextureOverride))
		{
			if (!index.IsShared(section.Value("hash")) || section.Setting("match_priority") is not null)
				continue;

			section.Set("match_priority", "0", after: "hash");
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.MatchPriorityAdded);
		}
	}
}
