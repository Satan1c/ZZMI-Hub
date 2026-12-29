using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal static class MergedBranches
{
	public static void Apply(LayoutRun run, ComponentSections component, List<PartCandidate> parts)
	{
		var ordered = parts.OrderBy(x => x.Part.FirstIndex).ToList();
		var survivor = ordered[0].Section;
		var block = Chain(ordered);

		survivor.Body.RemoveAll(n => n is IniEntry e && !e.Is("hash") && !e.Is("match_priority"));
		survivor.Body.RemoveAll(n => n is IniConditional);
		IniNodes.AddToEnd(survivor.Body, [block]);

		Candidates.RemoveOthers(run, ordered);
		run.Edited(component, survivor, MessageCode.PartSectionsBranched, component.Name, parts.Count);
	}

	private static IniConditional Chain(List<PartCandidate> ordered)
	{
		var block = new IniConditional();
		for (var i = 0; i < ordered.Count; i++)
		{
			var condition = PartBranches.Condition(ordered[i].Part.FirstIndex, ordered[i].Part.IndexCount);
			var branch = new IniBranch(i == 0 ? BranchKind.If : BranchKind.ElseIf, condition);
			branch.Body.AddRange(Candidates.CommandLines(ordered[i].Section).Select(IniNodes.Fresh));
			block.Branches.Add(branch);
		}

		return block;
	}
}
