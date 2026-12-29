using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods;

internal static class Lod0Reference
{
	public static (CharacterVersion Version, HashSet<ComponentSnapshot> FromAssets, CharacterVersion Textures) Of(
		string character,
		CharacterVersion lods,
		CharacterVersion latest,
		GeometryLoader? assets,
		List<string> notes)
	{
		var components = new List<ComponentSnapshot>();
		var textures = new List<ComponentSnapshot>();
		var fromAssets = new HashSet<ComponentSnapshot>();

		foreach (var component in lods.Components)
		{
			var current = latest.Components.FirstOrDefault(c => c.Name.Equals(component.Name, StringComparison.OrdinalIgnoreCase));
			var isCurrent = IsCurrent(component, latest);

			if (current is not null && assets?.Load(latest, current) is not null)
			{
				AddFromAssets(character, component, current, isCurrent, components, textures, notes);
				fromAssets.Add(current);
			}
			else if (isCurrent)
			{
				components.Add(component);
				textures.Add(component);
			}
			else
			{
				notes.Add(StaleWarning(character, component, current));
			}
		}

		return (new CharacterVersion { Date = lods.Date, Components = components }, fromAssets, new CharacterVersion { Date = lods.Date, Components = textures });
	}

	private static void AddFromAssets(
		string character,
		ComponentSnapshot component,
		ComponentSnapshot current,
		bool isCurrent,
		List<ComponentSnapshot> components,
		List<ComponentSnapshot> textures,
		List<string> notes)
	{
		if (!isCurrent)
			notes.Add($"info: {character} LoD0 {component.Name} taken from the asset repo, {Differs(component, current)}");

		components.Add(current);
		textures.Add(isCurrent ? WithTexturesOf(current, component) : current);
	}

	private static ComponentSnapshot WithTexturesOf(ComponentSnapshot component, ComponentSnapshot other) => new()
	{
		Name = component.Name,
		Parts = [.. component.Parts.Select(p => WithTexturesOf(p, other.Parts.FirstOrDefault(o => o.Class == p.Class)))],
	};

	private static PartSnapshot WithTexturesOf(PartSnapshot part, PartSnapshot? other) => new()
	{
		Class = part.Class,
		Classified = part.Classified,
		FirstIndex = part.FirstIndex,
		IndexCount = part.IndexCount,
		Textures = [.. part.Textures.Concat(other?.Textures ?? []).DistinctBy(t => (t.Slot, t.Hash))],
	};

	private static string StaleWarning(string character, ComponentSnapshot lod0, ComponentSnapshot? current) =>
		$"warning: {character} LoD0 {lod0.Name} is stale, {Differs(lod0, current)}; left out";

	private static string Differs(ComponentSnapshot lod0, ComponentSnapshot? current) => current switch
	{
		null => $"the latest asset data has no such component (LoD0 ib {lod0.Ib})",
		_ when !current.Ib.Equals(lod0.Ib, StringComparison.OrdinalIgnoreCase) => $"LoD0 ib {lod0.Ib}, latest ib {current.Ib}",
		_ => $"LoD0 position {lod0.Position}, latest position {current.Position} (same ib {lod0.Ib})",
	};

	private static bool IsCurrent(ComponentSnapshot lod0, CharacterVersion latest) =>
		latest.Components.Any(c =>
			c.Name.Equals(lod0.Name, StringComparison.OrdinalIgnoreCase)
			&& c.Ib.Equals(lod0.Ib, StringComparison.OrdinalIgnoreCase)
			&& (c.Position is null || lod0.Position is null || c.Position.Equals(lod0.Position, StringComparison.OrdinalIgnoreCase)));
}
