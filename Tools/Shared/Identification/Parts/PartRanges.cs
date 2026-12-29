using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Identification.Parts;

public static class PartRanges
{
	public static bool Has(IniSection section) =>
		section.IntSetting("match_first_index") is not null || section.IntSetting("match_index_count") is not null;

	public static bool IsComplete(IniSection section) =>
		section.IntSetting("match_first_index") is not null && section.IntSetting("match_index_count") is not null;

	public static void Write(IniSection section, PartSnapshot part)
	{
		section.Set("match_first_index", part.FirstIndex.ToString(), after: "hash");

		if (part.IndexCount is { } count)
			section.Set("match_index_count", count.ToString(), after: "match_first_index");
	}
}
