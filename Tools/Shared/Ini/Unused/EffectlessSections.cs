using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.Shared.Ini.Unused;

public static class EffectlessSections
{
	public static bool Remove(ModContext mod, string step, NameReferences references, FixerIndex? index = null)
	{
		var removed = false;

		foreach (var section in mod.Ini.Sections.Where(s => IsEffectless(s, index)).ToList())
		{
			var isList = section.Kind == IniSectionKind.CommandList;
			if (isList && !CanDrop(mod.Ini, section, references))
				continue;

			if (isList)
				DropCalls(mod, step, section);

			SectionRemoval.RemoveUnused(mod.Ini, section);
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.EffectlessSectionRemoved);
			removed = true;
		}

		return removed;
	}

	private static bool IsEffectless(IniSection section, FixerIndex? index)
	{
		if (section.Body.Any(n => n is IniRawLine))
			return false;

		// XXMI lifts the vertex limit of a buffer whose bare hash a section names, so such a section has an effect.
		if (section.Kind == IniSectionKind.TextureOverride && index?.IsDrawHash(section.Setting("hash")) == true)
			return false;

		return section.Kind switch
		{
			IniSectionKind.TextureOverride or IniSectionKind.ShaderOverride => section.Walk().All(l => IsMatchKey(l.Entry)),
			IniSectionKind.CommandList => section.Name.StartsWith("CommandList", StringComparison.OrdinalIgnoreCase) && !section.Walk().Any(),
			_ => false,
		};
	}

	public static bool IsMatchKey(IniEntry entry) => entry.Is("hash") || entry.Key.StartsWith("match_", StringComparison.OrdinalIgnoreCase);

	private static bool CanDrop(IniDocument ini, IniSection section, NameReferences references) =>
		ini.Namespace is null && !references.Live(section, except: ini);

	private static void DropCalls(ModContext mod, string step, IniSection list)
	{
		var calls = mod.Ini.Walk().Where("run").Where(l => l.Entry.ValueCode.Trim().Equals(list.Name, StringComparison.OrdinalIgnoreCase));

		foreach (var call in calls.ToList())
		{
			call.RemoveWithEmptyBlocks();
			EmptyTails.Trim(call);
			mod.IniEdited(step, ReportSubject.Of(call.Section, call.Entry), MessageCode.Dropped, $"`run = {list.Name}`, the command list is empty");
		}
	}
}
