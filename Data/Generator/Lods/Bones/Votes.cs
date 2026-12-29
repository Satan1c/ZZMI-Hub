using System.Numerics;
using ZZMI_Hub.Data.Generator.Geometry;
using ZZMI_Hub.Data.Generator.Lods.Nearest;

namespace ZZMI_Hub.Data.Generator.Lods.Bones;

internal readonly record struct LodVotes(Dictionary<int, int> Winners, double Coverage);

internal static class Votes
{
	private const float NearShare = 0.25f;

	public static LodVotes Of(
		IReadOnlyList<Vector3> lod0,
		SkinTable lod0Skins,
		LodNearest nearest,
		SkinTable lodSkins,
		IReadOnlyList<int> dropped)
	{
		var votes = dropped.ToDictionary(bone => bone, _ => new Dictionary<int, double>());
		var covered = 0;

		for (var vertex = 0; vertex < lod0.Count; vertex++)
		{
			if (nearest.Within(lod0[vertex], nearest.Diagonal * NearShare) is not { } match)
				continue;

			covered++;
			var at = Weights.At(lod0Skins, vertex);
			var hit = dropped.Where(at.ContainsKey).ToList();
			if (hit.Count == 0)
				continue;

			var target = Weights.At(lodSkins, match);
			foreach (var bone in hit)
			{
				foreach (var (kept, weight) in target)
					votes[bone][kept] = votes[bone].GetValueOrDefault(kept) + at[bone] * weight;
			}
		}

		return new LodVotes(Winners(votes), (double)covered / Math.Max(lod0.Count, 1));
	}

	private static Dictionary<int, int> Winners(Dictionary<int, Dictionary<int, double>> votes) =>
		votes.Select(v => (Dropped: v.Key, Kept: Weights.Best(v.Value))).Where(v => v.Kept is not null).ToDictionary(v => v.Dropped, v => v.Kept!.Value);
}
