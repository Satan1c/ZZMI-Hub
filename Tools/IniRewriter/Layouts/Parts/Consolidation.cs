using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal static class Consolidation
{
	public static void Run(LayoutRun run, ComponentSections component)
	{
		NullBinds.Normalize(run, component);
		PartCounts.FillCandidates(run, component);
		Consolidate(run, component);
	}

	private static void Consolidate(LayoutRun run, ComponentSections component)
	{
		var parts = Candidates.Of(component, component.Ib.ToList()).Where(part => !MovesToBlend(component, part.Section)).ToList();
		if (!CanCollapse(parts))
			return;

		if (BlendRekey.TryApply(run, component, parts))
			return;

		MergedBranches.Apply(run, component, parts);
	}

	public static void WarnNonCanonical(LayoutRun run, ComponentSections component)
	{
		foreach (var section in component.Ib)
		{
			var result = PartBranches.Of(section);
			if (result.Canonical)
				continue;

			foreach (var condition in result.NonCanonical)
				run.Warning(section, MessageCode.PartConditionNotCanonical, condition);
		}
	}

	private static bool MovesToBlend(ComponentSections component, IniSection part) =>
		Candidates.Skips(part) && part.IntValue("match_index_count") is not null && !string.IsNullOrEmpty(component.SourceOf(part).Blend);

	private static bool CanCollapse(List<PartCandidate> parts) =>
		parts.Count >= 2
		&& parts.Select(x => x.Part.FirstIndex).Distinct().Count() == parts.Count
		&& parts.Select(x => Candidates.Placement(x.Section)).Distinct().ToList() is [{ Length: > 0 }];
}
