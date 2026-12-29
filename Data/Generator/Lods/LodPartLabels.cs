using ZZMI_Hub.Data.FixerData.Lods;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods;

internal sealed class LodPartLabels(CharacterVersion lod0, CharacterVersion lod0Textures, Lod0Geometry? lod0Geometry)
{
	private readonly Dictionary<ComponentSnapshot, Dictionary<string, string>> _renamed = [];

	public IReadOnlyList<string?> Relabel(ComponentSnapshot component, IReadOnlyList<string?> partOf)
	{
		var renamed = _renamed.GetValueOrDefault(component);

		return [.. partOf.Select(c => c is not null && renamed?.GetValueOrDefault(c) is { } label ? label : null)];
	}

	public void Apply(int level, CharacterVersion version, GeometryLoader? geometry, List<string> notes)
	{
		var unverified = new List<string>();

		foreach (var component in version.Components)
		{
			var counterpart = lod0.Components.First(c => c.Name.Equals(component.Name, StringComparison.OrdinalIgnoreCase));
			var textured = lod0Textures.Components.First(c => c.Name.Equals(component.Name, StringComparison.OrdinalIgnoreCase));
			var match = LodPartMatch.Of(textured.Parts, component.Parts, BoxesOf(lod0Geometry?.Load(counterpart)), BoxesOf(geometry?.Load(version, component)));

			if (!match.Verified && component.Parts.Count > 1)
				unverified.Add(component.Name);

			var changes = match.Changes(component.Parts);
			if (changes.Count > 0)
				notes.Add($"{component.Name} LoD{level}: {string.Join(", ", changes)}");

			Remember(component, match);
			match.Relabel(component);
		}

		if (unverified.Count > 0)
			notes.Add($"LoD{level} keeps the part letters of {string.Join(", ", unverified)} unchecked");
	}

	private void Remember(ComponentSnapshot component, LodPartMatch match) =>
		_renamed[component] = component.Parts.Zip(match.Classes)
			.Where(p => p.Second is not null)
			.DistinctBy(p => p.First.Class)
			.ToDictionary(p => p.First.Class, p => p.Second!);

	private static Dictionary<string, PartBox>? BoxesOf(ComponentGeometry? geometry) => geometry is null ? null : PartBoxes.Of(geometry);
}
