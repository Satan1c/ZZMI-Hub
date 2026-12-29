using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public sealed record NamedBuffer(ResourceInfo Resource, IReadOnlyList<ResourceBinding> Bindings, IReadOnlyList<LayoutDeclaration> Declared)
{
	public static NamedBuffer? Find(ModContext mod, string step, string name, ModAnalysis? analysis = null)
	{
		analysis ??= mod.Analysis;
		if (analysis.ResourceNamed(name) is not { } resource)
		{
			mod.Report.Detail(step, new ReportSubject(name), MessageCode.NotInIni);
			return null;
		}

		var overrides = analysis.Overrides;
		var bindings = overrides.SelectMany(o => o.Bindings).Where(b => b.Resource == resource).DistinctBy(b => b.Entry.Entry).ToList();

		var declared = overrides
			.SelectMany(o => o.Layouts)
			.Where(d => bindings.Any(b => b.Entry.Container == d.Entry.Container && b.IsSlot(d.Slot)))
			.DistinctBy(d => d.Entry.Entry)
			.ToList();

		return new NamedBuffer(resource, bindings, declared);
	}
}
