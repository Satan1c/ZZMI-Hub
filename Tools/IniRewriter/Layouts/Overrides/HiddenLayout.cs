using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;
using ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static class HiddenLayout
{
	public static bool IsHidden(LayoutRun run, ComponentSections component) => HiddenComponents.AreHidden(run.Mod, component.Ib);

	public static void Reduce(LayoutRun run, ComponentSections component)
	{
		foreach (var part in component.Ib)
			PartCounts.Fill(run, component, part);

		Reduction.Apply(run.Mod, run.Step, new HiddenComponent(BlendOverrides.WithConverted(run, component), component.Ib, component.Texcoord, HiddenTextures.Owned(run.Mod, component.Ib, [])));
	}
}
