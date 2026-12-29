using System.Numerics;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods.Frames;

internal sealed class LodFrames(CharacterVersion lod0, Lod0Geometry? lod0Geometry)
{
	private readonly record struct Unjudged(ComponentSnapshot Component, int Level, Vector3[] Expected, Vector3[] Actual);

	private readonly List<Unjudged> _unjudged = [];
	private readonly List<(LodRotation Rotation, int Level)> _found = [];

	public void Apply(int level, CharacterVersion version, GeometryLoader? geometry, List<string> notes)
	{
		if (lod0Geometry is null || geometry is null)
			return;

		foreach (var component in version.Components)
		{
			var counterpart = lod0.Components.First(c => c.Name.Equals(component.Name, StringComparison.OrdinalIgnoreCase));
			if (VerticesOf(lod0Geometry.Load(counterpart)) is not { } expected || VerticesOf(geometry.Load(version, component)) is not { } actual)
				continue;

			Judge(component, level, expected, actual, notes);
		}
	}

	public void Judge(ComponentSnapshot component, int level, Vector3[] expected, Vector3[] actual, List<string> notes)
	{
		var placement = Detector.Detect(expected, actual);

		if (placement is null)
			_unjudged.Add(new Unjudged(component, level, expected, actual));
		else if (!placement.Value.IsUnmoved)
			Place(component, level, placement.Value, notes);
	}

	public void Borrow(List<string> notes)
	{
		var candidates = AxisFrame.Rotations.Select(AxisFrame.ToRotation).OfType<LodRotation>().Where(r => _found.Any(f => f.Rotation == r)).ToList();

		foreach (var (component, level, expected, actual) in _unjudged)
		{
			if (Detector.Borrow(expected, actual, candidates, SharedRotation(level)) is { } placement)
				Place(component, level, placement, notes, borrowed: true);
		}
	}

	private void Place(ComponentSnapshot component, int level, Placement placement, List<string> notes, bool borrowed = false)
	{
		component.Rotation = placement.Rotation;
		component.Offset = placement.Offset;

		if (!borrowed && placement.Rotation is { } rotation)
			_found.Add((rotation, level));

		notes.Add($"{component.Name} LoD{level}: {placement}{(borrowed ? " (borrowed)" : "")}");
	}

	private LodRotation? SharedRotation(int level)
	{
		var rotations = _found.Where(f => f.Level == level).Select(f => f.Rotation).Distinct().ToList();
		return rotations.Count == 1 ? rotations[0] : null;
	}

	private static Vector3[]? VerticesOf(ComponentGeometry? geometry)
	{
		if (geometry is null)
			return null;

		var used = geometry.Positions.Where((_, i) => geometry.PartOf[i] is not null).ToArray();
		return used.Length > 0 ? used : geometry.Positions;
	}
}
