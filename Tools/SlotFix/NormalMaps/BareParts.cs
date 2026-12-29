using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;

namespace ZZMI_Hub.Tools.SlotFix.NormalMaps;

internal static class BareParts
{
	public static bool LacksNormalMap(PartSnapshot? part) =>
		part is { Textures.Count: > 0 } && part.Textures.All(t => SlotTexture.SlotOf(t.Slot) != SlotTexture.NormalMap);

	public static bool LacksNormalMap(SlotRun run, List<ComponentSections> components, IniSection section)
	{
		var drawn = Sources(run, components, section).Select(source => Drawn(source, section)).ToList();

		return drawn.Count > 0 && drawn.All(parts => parts.Count > 0 && parts.All(LacksNormalMap));
	}

	private static IEnumerable<ComponentSnapshot> Sources(SlotRun run, List<ComponentSections> components, IniSection section)
	{
		if (components.Find(c => c.Ib.Contains(section)) is { } component)
			return [component.SourceOf(section)];

		return section.Setting("hash") is { } hash
			? run.Options.Index!.Find(hash).Where(r => r.Kind != HashKind.Texture).Select(r => r.Component)
			: [];
	}

	private static List<PartSnapshot> Drawn(ComponentSnapshot component, IniSection section)
	{
		if (section.Setting("match_first_index") is null)
			return component.Parts;

		return PartLookup.Find(component, section) is { } part ? [part] : [];
	}
}
