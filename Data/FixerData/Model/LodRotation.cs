using System.Text.Json.Serialization;

namespace ZZMI_Hub.Data.FixerData.Model;

public sealed record LodRotation
{
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public float X { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public float Y { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public float Z { get; init; }

	[JsonIgnore]
	public bool IsNone => X == 0 && Y == 0 && Z == 0;

	public static bool IsNoneOrNull(LodRotation? rotation) => rotation is null || rotation.IsNone;
}
