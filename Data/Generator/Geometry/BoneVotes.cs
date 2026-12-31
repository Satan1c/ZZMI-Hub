using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal sealed class BoneVotes
{
	private const double WeightTolerance = 1e-3;
	internal const double NoWeight = 1e-6;
	internal const int ShareDecimals = 4;

	private readonly Dictionary<string, Dictionary<int, Dictionary<int, double>>> _votes = [];
	private readonly BoneOverlaps _overlaps = new();

	public void Add(string target, SkinTable beforeTable, int before, SkinTable afterTable, int after)
	{
		var oldBones = beforeTable.BonesOf(before);
		var oldWeights = beforeTable.WeightsOf(before);
		var newBones = afterTable.BonesOf(after);
		var newWeights = afterTable.WeightsOf(after);

		_overlaps.Add(target, beforeTable, before, afterTable, after);

		for (var i = 0; i < oldBones.Length; i++)
		{
			var weight = oldWeights[i];
			if (weight <= NoWeight || CountSame(oldBones.Length, oldWeights, weight) > 1)
				continue;

			if (SoleMatch(newBones.Length, newWeights, weight) is var match and >= 0)
				Vote(target, oldBones[i], newBones[match], weight);
		}
	}

	public Dictionary<int, BoneLink> Links(string target) =>
		Voted(target).Concat(_overlaps.Links(target, HasVotes)).OrderBy(pair => pair.Key).ToDictionary();

	private bool HasVotes(int oldBone) => _votes.Values.Any(byOld => byOld.ContainsKey(oldBone));

	private Dictionary<int, BoneLink> Voted(string target)
	{
		if (!_votes.TryGetValue(target, out var byOld))
			return [];

		return byOld.OrderBy(pair => pair.Key).ToDictionary(
			pair => pair.Key,
			pair => new BoneLink
			{
				To = pair.Value.MaxBy(v => v.Value).Key,
				Share = Math.Round(pair.Value.Values.Sum() / TotalWeight(pair.Key), ShareDecimals),
			});
	}

	private double TotalWeight(int oldBone) =>
		_votes.Values.Sum(byOld => byOld.TryGetValue(oldBone, out var byNew) ? byNew.Values.Sum() : 0);

	private void Vote(string target, int oldBone, int newBone, double weight)
	{
		if (!_votes.TryGetValue(target, out var byOld))
			_votes[target] = byOld = [];
		if (!byOld.TryGetValue(oldBone, out var byNew))
			byOld[oldBone] = byNew = [];

		byNew[newBone] = byNew.GetValueOrDefault(newBone) + weight;
	}

	private static int CountSame(int bones, ReadOnlySpan<double> weights, double weight)
	{
		var count = 0;
		for (var i = 0; i < bones; i++)
		{
			if (weights[i] > NoWeight && Same(weights[i], weight))
				count++;
		}

		return count;
	}

	private static int SoleMatch(int bones, ReadOnlySpan<double> weights, double weight)
	{
		var found = -1;
		for (var i = 0; i < bones; i++)
		{
			if (!(weights[i] > NoWeight && Same(weights[i], weight)))
				continue;

			if (found >= 0)
				return -1;

			found = i;
		}

		return found;
	}

	private static bool Same(double a, double b) => Math.Abs(a - b) < WeightTolerance;
}
