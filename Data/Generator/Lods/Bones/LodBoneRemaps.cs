using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;
using ZZMI_Hub.Data.Generator.Lods.Frames;

namespace ZZMI_Hub.Data.Generator.Lods.Bones;

internal sealed class LodBoneRemaps(CharacterVersion lod0, Lod0Geometry? lod0Geometry, LodPartLabels labels)
{
	public void Apply(int level, CharacterVersion version, GeometryLoader? geometry, List<string> notes)
	{
		if (lod0Geometry is null || geometry is null)
			return;

		var unskinned = new List<string>();

		foreach (var component in version.Components)
		{
			var counterpart = lod0.Components.First(c => c.Name.Equals(component.Name, StringComparison.OrdinalIgnoreCase));
			if (lod0Geometry.Load(counterpart) is not { } expected || geometry.Load(version, component) is not { } actual)
				continue;

			if (!HasSkin(expected) || !HasSkin(actual))
			{
				unskinned.Add(component.Name);
				continue;
			}

			var remap = Remaps.Of(
				expected,
				Labelled(component, actual),
				new Placement(component.Rotation, component.Offset),
				out var overlapping);
			if (!overlapping)
				notes.Add($"{component.Name} LoD{level}: LoD0 and LoD{level} don't overlap, bone remap skipped");

			Record(component, level, remap, notes);
		}

		if (unskinned.Count > 0)
			notes.Add($"LoD{level} bone remap skipped for {string.Join(", ", unskinned)}: no skin data");
	}

	private ComponentGeometry Labelled(ComponentSnapshot component, ComponentGeometry geometry) => new()
	{
		Component = geometry.Component,
		Positions = geometry.Positions,
		Skins = geometry.Skins,
		PartOf = labels.Relabel(component, geometry.PartOf),
	};

	private static void Record(ComponentSnapshot component, int level, SortedDictionary<int, BoneReplacement>? remap, List<string> notes)
	{
		if (remap is null)
			return;

		component.BoneRemap = remap.ToDictionary(r => r.Key, r => r.Value.Targets);

		var replacements = remap.Select(r => $"{r.Key}->{Describe(r.Value.Targets)}({r.Value.Rule})");
		notes.Add($"{component.Name} LoD{level}: bone remap {string.Join(", ", replacements)}");
	}

	private static string Describe(IReadOnlyList<BoneLink> targets) =>
		targets.Count == 1 ? $"{targets[0].To}" : string.Join("+", targets.Select(t => $"{t.To}x{t.Share:0.##}"));

	private static bool HasSkin(ComponentGeometry geometry) => geometry.Skins.BoneCounts.Any(count => count > 0);
}
