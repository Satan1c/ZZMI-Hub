using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.Shared.Buffers.Layouts;

public static class MissingLayouts
{
	public static bool WarnOfBlend(ModContext mod, string step, ComponentPlan plan, ComponentResources resources) =>
		WarnWhenChanged(mod, step, plan, resources, BufferRole.Blend, c => c.Blend, MessageCode.BlendLayoutMissing);

	public static bool WarnWhenChanged(ModContext mod, string step, ComponentPlan plan, ComponentResources resources, BufferRole role, Func<ComponentSnapshot, string?> hash, MessageCode code)
	{
		var latest = plan.Targets.Select(t => t.Latest is { } component ? hash(component) : null).FirstOrDefault(h => !string.IsNullOrEmpty(h));
		if (latest is null || plan.From is not { } source || hash(source) is not { } from || from.Equals(latest, StringComparison.OrdinalIgnoreCase))
			return false;

		var buffers = resources.Of(role).ToList();
		foreach (var section in buffers.Select(resource => resource.Section).Where(section => !IsReported(mod, step, section, code)))
			mod.Report.Warning(step, ReportSubject.Of(section), code, plan.Match.Owner);

		return buffers.Count > 0;
	}

	private static bool IsReported(ModContext mod, string step, IniSection section, MessageCode code) =>
		mod.Report.Entries.Any(entry => entry.Step != step && entry.Code == code && entry.Subject?.Name == section.Name);
}
