using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Identification.Parts;

public static class PartLookup
{
	public static PartSnapshot? Find(ComponentSnapshot component, IniSection section) =>
		section.IntValue("match_first_index") is { } first
			? component.Parts.FirstOrDefault(p => p.FirstIndex == first)
			: component.Parts is [var only] ? only : null;
}
