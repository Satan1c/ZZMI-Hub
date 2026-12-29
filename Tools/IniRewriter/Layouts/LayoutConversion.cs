using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Limits;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts;

internal static class LayoutConversion
{
	public static IReadOnlyCollection<string> Run(ModContext mod, string step, FixerIndex index)
	{
		if (Open(mod, step, index) is not ({ } run, { } components))
			return [];

		var paired = NamedLimits.Pair(run, components);

		foreach (var component in components)
			Convert(run, component, paired.GetValueOrDefault(component) ?? []);

		NamedLimits.WarnAboutUnpaired(run, components, paired);

		DuplicateOverrides.Remove(run);
		WarnAboutUnknown(run);

		return run.Changed;
	}

	public static void RunParts(ModContext mod, string step, FixerIndex index)
	{
		if (Open(mod, step, index) is not ({ } run, { } components))
			return;

		foreach (var component in components)
		{
			WholeIbSections.Split(run, component);
			Consolidation.Run(run, component);
		}
	}

	private static (LayoutRun Run, List<ComponentSections> Components)? Open(ModContext mod, string step, FixerIndex index)
	{
		var fingerprint = ModFingerprint.Of(mod, index);
		if (fingerprint.Components.Count == 0)
			return null;

		var run = new LayoutRun(mod, step, fingerprint.Overrides.Select(o => o.Override.Section).ToHashSet(), index);

		return (run, fingerprint.Components.Select(match => ComponentSections.Find(fingerprint, match, mod)).ToList());
	}

	private static void Convert(LayoutRun run, ComponentSections component, IReadOnlyList<IniSection> paired)
	{
		var hidden = HiddenLayout.IsHidden(run, component);

		DrawCounts.Correct(run, component, Facts.Read(run, component));

		var oldStyle = VertexOverrides.Convert(run, component) || IndexBuffers.HasBare(component);

		var size = MeshSize.Of(run, Facts.Read(run, component), PositionBuffers.Of(run, component));

		VertexLimits.Fill(run, component, component.Draw.Concat(paired).Concat(LodLimits.Of(run.Ini, component)), size);

		IndexBuffers.Convert(run, component, oldStyle);
		WholeIbSections.Split(run, component);

		if (hidden)
			HiddenLayout.Reduce(run, component);

		Consolidation.WarnNonCanonical(run, component);
		Consolidation.Run(run, component);
	}

	private static void WarnAboutUnknown(LayoutRun run)
	{
		foreach (var section in OldStyleOverrides.Unknown(run))
			run.Info(ReportSubject.Of(section), MessageCode.LayoutUnknownComponent);
	}
}
