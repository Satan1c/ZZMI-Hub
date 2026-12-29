using System.Numerics;
using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods.Bones;

internal static class Fallbacks
{
	public static Dictionary<int, int> Cooccurring(SkinTable lod0Skins, IReadOnlyList<int> dropped, IReadOnlySet<int> kept)
	{
		var shared = dropped.ToDictionary(bone => bone, _ => new Dictionary<int, double>());

		for (var vertex = 0; vertex < lod0Skins.BoneCounts.Length; vertex++)
		{
			var at = Weights.At(lod0Skins, vertex);
			foreach (var bone in dropped.Where(at.ContainsKey))
			{
				foreach (var other in at.Keys.Where(kept.Contains))
					shared[bone][other] = shared[bone].GetValueOrDefault(other) + Math.Min(at[bone], at[other]);
			}
		}

		return shared.Select(s => (Dropped: s.Key, Kept: Weights.Best(s.Value))).Where(s => s.Kept is not null).ToDictionary(s => s.Dropped, s => s.Kept!.Value);
	}

	public static Dictionary<int, int> Nearest(IReadOnlyList<Vector3> lod0, SkinTable lod0Skins, IReadOnlyList<int> dropped, IReadOnlySet<int> kept)
	{
		var centres = Centres(lod0, lod0Skins);
		var candidates = kept.Where(centres.ContainsKey).Order().ToList();
		var result = new Dictionary<int, int>();

		foreach (var bone in dropped.Where(centres.ContainsKey).Where(_ => candidates.Count > 0))
			result[bone] = candidates.MinBy(other => Vector3.DistanceSquared(centres[other], centres[bone]));

		return result;
	}

	private static Dictionary<int, Vector3> Centres(IReadOnlyList<Vector3> lod0, SkinTable lod0Skins)
	{
		var sums = new Dictionary<int, (Vector3 Sum, double Weight)>();

		for (var vertex = 0; vertex < lod0.Count; vertex++)
		{
			foreach (var (bone, weight) in Weights.At(lod0Skins, vertex))
			{
				var (sum, total) = sums.GetValueOrDefault(bone);
				sums[bone] = (sum + lod0[vertex] * (float)weight, total + weight);
			}
		}

		return sums.ToDictionary(s => s.Key, s => s.Value.Sum / (float)s.Value.Weight);
	}
}
