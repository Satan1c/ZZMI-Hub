using System.Numerics;
using ZZMI_Hub.Data.FixerData.Lods;
using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods;

internal static class PartBoxes
{
	public static Dictionary<string, PartBox> Of(ComponentGeometry geometry)
	{
		var seen = new Dictionary<string, (Vector3 Min, Vector3 Max, Vector3 Sum, int Count)>();
		for (var i = 0; i < geometry.Positions.Length; i++)
		{
			if (geometry.PartOf[i] is not { } partClass)
				continue;

			var p = geometry.Positions[i];
			seen[partClass] = seen.TryGetValue(partClass, out var s)
				? (Vector3.Min(s.Min, p), Vector3.Max(s.Max, p), s.Sum + p, s.Count + 1)
				: (p, p, p, 1);
		}

		return seen.ToDictionary(kv => kv.Key, kv => new PartBox(kv.Value.Min, kv.Value.Max, kv.Value.Sum / kv.Value.Count));
	}
}
