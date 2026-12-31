using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Lods.Bones;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal sealed class BoneOverlaps
{
	// Chosen from the assets: a clear repaint has 35 vertices and overlaps by 0.86 against 0.06;
	// a bone with mere traces of weight has up to 12 vertices, and an ambiguous one overlaps by 0.98 against 0.90.
	private const int MinimumVertices = 16;
	private const double MinimumOverlap = 0.5;
	private const double MinimumLead = 3;

	private readonly Dictionary<string, TargetWeights> _targets = [];

	public void Add(string target, SkinTable beforeTable, int before, SkinTable afterTable, int after)
	{
		if (!_targets.TryGetValue(target, out var weights))
			_targets[target] = weights = new TargetWeights();

		weights.Add(Weights.At(beforeTable, before), Weights.At(afterTable, after));
	}

	public IEnumerable<KeyValuePair<int, BoneLink>> Links(string target, Func<int, bool> isVoted)
	{
		if (!_targets.TryGetValue(target, out var weights))
			yield break;

		foreach (var oldBone in weights.Vertices.Keys.Where(bone => !isVoted(bone)))
		{
			if (ClearTarget(weights, oldBone) is { } newBone)
				yield return new(oldBone, new BoneLink { To = newBone, Share = Share(weights, oldBone) });
		}
	}

	private int? ClearTarget(TargetWeights weights, int oldBone)
	{
		if (weights.Vertices[oldBone] < MinimumVertices)
			return null;

		var overlaps = weights.Common[oldBone].ToDictionary(common => common.Key, common => Overlap(weights, oldBone, common.Key));
		if (Weights.Best(overlaps) is not { } best || overlaps[best] < MinimumOverlap)
			return null;

		var runnerUp = overlaps.Where(overlap => overlap.Key != best).Select(overlap => overlap.Value).DefaultIfEmpty().Max();

		return overlaps[best] >= runnerUp * MinimumLead ? best : null;
	}

	// Divides by the union of both weights, so that a big new bone does not win merely by covering every vertex.
	private double Overlap(TargetWeights weights, int oldBone, int newBone)
	{
		var common = weights.Common[oldBone][newBone];

		return common / (TotalWeight(oldBone) + weights.New[newBone] - common);
	}

	private double Share(TargetWeights weights, int oldBone) =>
		Math.Round(weights.Old[oldBone] / TotalWeight(oldBone), BoneVotes.ShareDecimals);

	private double TotalWeight(int oldBone) => _targets.Values.Sum(weights => weights.Old.GetValueOrDefault(oldBone));

	private sealed class TargetWeights
	{
		public Dictionary<int, int> Vertices { get; } = [];

		public Dictionary<int, double> Old { get; } = [];

		public Dictionary<int, double> New { get; } = [];

		public Dictionary<int, Dictionary<int, double>> Common { get; } = [];

		public void Add(Dictionary<int, double> before, Dictionary<int, double> after)
		{
			foreach (var (bone, weight) in after)
				New[bone] = New.GetValueOrDefault(bone) + weight;

			foreach (var (bone, weight) in before)
			{
				Vertices[bone] = Vertices.GetValueOrDefault(bone) + 1;
				Old[bone] = Old.GetValueOrDefault(bone) + weight;
				AddCommon(bone, weight, after);
			}
		}

		private void AddCommon(int oldBone, double oldWeight, Dictionary<int, double> after)
		{
			if (!Common.TryGetValue(oldBone, out var byNew))
				Common[oldBone] = byNew = [];

			foreach (var (newBone, newWeight) in after)
				byNew[newBone] = byNew.GetValueOrDefault(newBone) + Math.Min(oldWeight, newWeight);
		}
	}
}
