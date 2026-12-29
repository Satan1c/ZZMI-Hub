using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal static class PartCounts
{
	public static void FillCandidates(LayoutRun run, ComponentSections component)
	{
		foreach (var section in component.Ib.Where(Candidates.IsCandidate).ToList())
			Fill(run, component, section);
	}

	public static void Fill(LayoutRun run, ComponentSections component, IniSection part)
	{
		if (part.IntValue("match_first_index") is null || part.Value("match_index_count") is not null)
			return;

		var fixer = PartLookup.Find(component.SourceOf(part), part);
		if (fixer?.IndexCount is not { } count)
			return;

		part.Set("match_index_count", count.ToString(), after: "match_first_index");
		run.Edited(component, part, MessageCode.Added, $"`match_index_count = {count}`");
	}
}
