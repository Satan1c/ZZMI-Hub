using System.Numerics;

namespace ZZMI_Hub.Data.Generator.Lods.Frames;

internal readonly record struct Cloud(Vector3 Min, Vector3 Max, Vector3 Mean)
{
	public Vector3 Centre => (Min + Max) / 2;

	public Vector3 Size => Max - Min;

	public float Diagonal => Size.Length();

	public static Cloud Of(IReadOnlyList<Vector3> points) =>
		new(points.Aggregate(Vector3.Min), points.Aggregate(Vector3.Max), points.Aggregate(Vector3.Zero, (sum, p) => sum + p) / points.Count);

	public Cloud In(sbyte[] frame)
	{
		var corners = new List<Vector3>(8);
		for (var i = 0; i < 8; i++)
			corners.Add(AxisFrame.Apply(frame, new Vector3((i & 1) == 0 ? Min.X : Max.X, (i & 2) == 0 ? Min.Y : Max.Y, (i & 4) == 0 ? Min.Z : Max.Z)));

		return Of(corners) with { Mean = AxisFrame.Apply(frame, Mean) };
	}
}
