using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal static class BlendRekey
{
	public static bool TryApply(LayoutRun run, ComponentSections component, List<PartCandidate> parts)
	{
		if (component.Source.Blend is not { } blend || parts.Any(x => Candidates.Skips(x.Section)))
			return false;

		var covered = parts.Select(x => x.Part.Class).ToHashSet(StringComparer.OrdinalIgnoreCase);
		if (component.Source.Parts.Any(p => !covered.Contains(p.Class)))
			return false;

		var ordered = parts.OrderBy(x => x.Part.FirstIndex).ToList();
		var survivor = ordered[0].Section;

		survivor.Set("hash", blend);
		survivor.Body.RemoveAll(n => n is IniEntry e && (e.Is("match_first_index") || e.Is("match_index_count")));

		Candidates.RemoveOthers(run, ordered);
		run.Edited(component, survivor, MessageCode.PartSectionsRekeyed, component.Name, parts.Count);
		return true;
	}
}
