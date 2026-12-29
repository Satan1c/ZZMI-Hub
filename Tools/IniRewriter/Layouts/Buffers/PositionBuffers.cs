using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Limits;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

internal static class PositionBuffers
{
	public static IReadOnlyList<string> Of(LayoutRun run, ComponentSections component)
	{
		var roots = component.Position.Concat(component.Blend).Concat(component.Draw).Concat(LodLimits.Of(run.Ini, component)).ToList();
		var shared = Shared(run, component, roots);

		return roots.SelectMany(run.Mod.NamespaceAnalysis.Expand)
			.Where(e => !shared.Contains(e.Section))
			.Where("vb0")
			.Select(e => ModAnalysis.ResourceName(e.Entry.ValueCode))
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private static HashSet<IniSection> Shared(LayoutRun run, ComponentSections component, List<IniSection> roots) =>
		CommandLists.Reached(run, roots).Where(list => CommandLists.IsShared(run, list, component, roots)).ToHashSet();
}
