using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator.Lods.Frames;

internal readonly record struct Placement(LodRotation? Rotation, LodOffset? Offset)
{
	public static Placement Unmoved => new(null, null);

	public bool IsUnmoved => Rotation is null && Offset is null;

	public override string ToString() => string.Join(", ", new[]
	{
		Rotation is { } r ? $"rotation {r.X},{r.Y},{r.Z}" : null,
		Offset is { } o ? $"offset {o.X},{o.Y},{o.Z}" : null,
	}.OfType<string>());
}
