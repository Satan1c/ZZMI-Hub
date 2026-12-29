using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static class SkinningSkips
{
	public static bool LeavesParts(LayoutRun run, ComponentSections component)
	{
		if (component.Blend.SelectMany(run.Mod.NamespaceAnalysis.Expand).Any(line => ComponentBlend.IsSkip(line.Entry)))
			return false;

		var hiding = run.Mod.Analysis.Overrides.Where(info => component.Ib.Contains(info.Section) && Hides(run, info)).ToList();
		if (hiding.Any(info => info.PartRefs.Count == 0))
			return false;

		return component.Source.Parts.Any(part => !hiding.Any(info => IsFor(component, info, part)));
	}

	public static void Narrow(IEnumerable<IniSection> sections)
	{
		foreach (var section in sections)
			Narrow(section.Body);
	}

	private static void Narrow(List<IniNode> body)
	{
		var toggles = body.OfType<IniConditional>().SelectMany(block => block.Branches).Where(branch => !SkinningPasses.Is(branch)).ToList();
		foreach (var toggle in toggles)
			Narrow(toggle.Body);

		if (body.OfType<IniEntry>().FirstOrDefault(ComponentBlend.IsSkip) is not { } skip)
			return;

		if (body.OfType<IniConditional>().SelectMany(block => block.Branches).FirstOrDefault(SkinningPasses.Is) is { } skinning)
			skinning.Body.Insert(0, IniNodes.Fresh(skip));
		else
			body.Insert(body.IndexOf(skip), IniNodes.If(VertexOverrides.SkinningPass, [IniNodes.Fresh(skip)]));

		body.Remove(skip);
	}

	private static bool Hides(LayoutRun run, OverrideInfo info) =>
		ComponentBlend.SkipsAlways(info) || SteadyDraws.Has(info) || HiddenParts.IsHidden(run.Mod, info)
		|| info.PartRefs.Any(part => part.Location == PartLocation.Branch);

	private static bool IsFor(ComponentSections component, OverrideInfo info, PartSnapshot part) =>
		component.SourceOf(info.Section).Parts.Any(own => own.Class == part.Class && info.PartRefs.Any(r => r.FirstIndex == own.FirstIndex));
}
