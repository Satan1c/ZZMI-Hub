using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

internal static class NullBinds
{
	public static void Normalize(LayoutRun run, ComponentSections component)
	{
		foreach (var section in component.Ib.ToList())
		{
			if (section.Body.OfType<IniEntry>().FirstOrDefault(e => e.Is("ib")) is not { } ib || !IniNodes.IsNull(ib.ValueCode))
				continue;

			var handling = section.Body.OfType<IniEntry>().FirstOrDefault(e => e.Is("handling"));
			if (handling is not null && !string.Equals(handling.ValueCode.Trim(), "skip", StringComparison.OrdinalIgnoreCase))
				continue;

			if (handling is null)
			{
				ib.Key = "handling";
				ib.Value = "skip";
			}
			else
				section.Body.Remove(ib);

			run.Edited(component, section, MessageCode.NullBindReplaced, component.Name);
		}
	}
}
