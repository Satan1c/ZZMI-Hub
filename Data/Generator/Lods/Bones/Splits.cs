using System.Numerics;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;
using ZZMI_Hub.Data.Generator.Lods.Nearest;

namespace ZZMI_Hub.Data.Generator.Lods.Bones;

internal static class Splits
{
	private const float TightSpacings = 4f;
	private const int MinMatches = 3;
	private const double MinMatchedWeight = 0.5;

	private const int MaxTargets = 3;
	private const double MinShare = 0.10;
	private const int ShareDecimals = 4;

	private sealed class Tally
	{
		public readonly Dictionary<int, double> Kept = [];
		public double Total;
		public double Matched;
		public int Matches;
	}

	public static Dictionary<int, IReadOnlyList<BoneLink>> Of(
		IReadOnlyList<Vector3> lod0,
		IReadOnlyList<string?> lod0Parts,
		SkinTable lod0Skins,
		LodPartNearest nearest,
		SkinTable lodSkins,
		IReadOnlyList<int> dropped)
	{
		var result = new Dictionary<int, IReadOnlyList<BoneLink>>();
		var tallies = dropped.ToDictionary(bone => bone, _ => new Tally());

		for (var vertex = 0; vertex < lod0.Count; vertex++)
			Count(tallies, Weights.At(lod0Skins, vertex), Match(nearest.For(lod0Parts[vertex]), lod0[vertex]), lodSkins);

		foreach (var (bone, tally) in tallies.Where(t => Enough(t.Value)))
		{
			if (Targets(tally.Kept) is { Count: > 0 } targets)
				result[bone] = targets;
		}

		return result;
	}

	private static int? Match(LodNearest nearest, Vector3 point)
	{
		var radius = nearest.Spacing() * TightSpacings;

		return radius > 0 ? nearest.Within(point, radius) : null;
	}

	private static void Count(Dictionary<int, Tally> tallies, Dictionary<int, double> at, int? match, SkinTable lodSkins)
	{
		var target = match is { } found ? Weights.At(lodSkins, found) : null;

		foreach (var (bone, tally) in tallies.Where(t => at.ContainsKey(t.Key)))
		{
			tally.Total += at[bone];
			if (target is null)
				continue;

			tally.Matched += at[bone];
			tally.Matches++;
			foreach (var (kept, weight) in target)
				tally.Kept[kept] = tally.Kept.GetValueOrDefault(kept) + at[bone] * weight;
		}
	}

	private static bool Enough(Tally tally) => tally.Matches >= MinMatches && tally.Matched >= tally.Total * MinMatchedWeight;

	private static List<BoneLink> Targets(Dictionary<int, double> kept)
	{
		var sum = kept.Values.Sum();
		var chosen = kept.Where(k => sum > 0 && k.Value / sum >= MinShare)
			.OrderByDescending(k => k.Value).ThenBy(k => k.Key)
			.Take(MaxTargets)
			.ToList();

		var chosenSum = chosen.Sum(k => k.Value);

		return [.. chosen.Select(k => new BoneLink { To = k.Key, Share = Math.Round(k.Value / chosenSum, ShareDecimals) })];
	}
}
