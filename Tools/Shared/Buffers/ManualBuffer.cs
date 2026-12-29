using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public static class ManualBuffer
{
	public static NamedBuffer? Find(ModContext mod, string step, string name)
	{
		if (mod.Analysis.ResourceNamed(name) is null && !mod.Workspace.Mods.Any(other => other.Analysis.ResourceNamed(name) is not null))
		{
			mod.Report.Error(step, new ReportSubject(name), MessageCode.ManualResourceMissing);
			return null;
		}

		return NamedBuffer.Find(mod, step, name);
	}
}
