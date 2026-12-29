using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Ini.Renames;

public static class SectionRenames
{
	public static void Apply(ModContext mod, string step, IReadOnlyList<(IniSection Section, string Name)> renames, List<ModContext> related, MessageCode code)
	{
		var map = renames.ToDictionary(r => r.Section.Name, r => r.Name, StringComparer.OrdinalIgnoreCase);

		foreach (var other in related.Where(other => other.IsWritten || mod.NamespaceGroup.Contains(other)))
			FollowRenames(mod, step, map, other);

		foreach (var (section, name) in renames)
		{
			var about = ReportSubject.Of(section);
			mod.Ini.Rename(section, name);
			mod.IniEdited(step, about, code, name);
		}
	}

	private static void FollowRenames(ModContext mod, string step, Dictionary<string, string> map, ModContext other)
	{
		var renames = other == mod
			? map
			: map.Where(r => other.Ini.Find(r.Key) is null).ToDictionary(r => r.Key, r => r.Value, StringComparer.OrdinalIgnoreCase);
		var lines = RenameReferences.Update(other.Ini, renames);

		if (lines > 0 && other != mod)
			other.IniEdited(step, null, MessageCode.ReferencesRenamed, lines);
	}
}
