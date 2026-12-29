using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Strides;

public sealed class UavStrideRule : IIniRule
{
	private const string Key = "uav_byte_stride";

	public void Apply(ModContext mod, string step, bool fix)
	{
		foreach (var setting in mod.Ini.Walk().Where(Key).ToList())
		{
			var about = ReportSubject.Of(setting.Section, setting.Entry);
			if (!fix)
			{
				mod.Report.Info(step, about, MessageCode.UavStrideUnused);
				continue;
			}

			setting.Container.Remove(setting.Entry);
			mod.IniEdited(step, about, MessageCode.UavStrideRemoved);
		}
	}
}
