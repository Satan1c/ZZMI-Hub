using System.Numerics;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal sealed class ComponentGeometry
{
	public required string Component { get; init; }

	public required Vector3[] Positions { get; init; }

	public required SkinTable Skins { get; init; }

	public required IReadOnlyList<string?> PartOf { get; init; }
}
