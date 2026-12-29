using System.Numerics;

namespace ZZMI_Hub.Data.FixerData.Lods;

public readonly record struct PartBox(Vector3 Min, Vector3 Max, Vector3 Centroid)
{
	public float Distance(PartBox other, float scale) =>
		(Vector3.Distance(Min, other.Min) + Vector3.Distance(Max, other.Max) + Vector3.Distance(Centroid, other.Centroid)) / scale;
}
