using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.LodOverrides.Copies;
using ZZMI_Hub.Tools.Shared.Planning;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.LodOverrides;

internal static class SharedCommands
{
	public static string? Ensure(ModContext mod, string step, IniSection section)
	{
		HoistedSettings.Apply(mod, step, section);

		var commands = section.Body.Where(n => !(n is IniEntry entry && OverrideKeys.IsSetting(entry.Key))).ToList();
		var entries = commands.Where(n => n is not (IniBlank or IniComment)).ToList();
		if (entries.Count == 0)
			return null;

		if (entries is [IniEntry { Value: { } existing } only] && only.Is("run"))
			return existing;

		var name = SectionNames.Unique(mod.Ini, Naming.Derive("CommandList", section.Name));
		var list = new IniSection(name);
		list.Body.AddRange(commands);

		section.Body.RemoveAll(commands.Contains);
		section.Body.Add(new IniEntry("run", name));
		mod.Ini.InsertAfter(section, list);
		mod.IniEdited(step, ReportSubject.Of(section), MessageCode.CommandsMoved, name);
		return name;
	}
}
