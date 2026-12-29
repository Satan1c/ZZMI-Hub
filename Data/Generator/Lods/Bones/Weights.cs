using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods.Bones;

internal static class Weights
{
	public static HashSet<int> Used(SkinTable skins)
	{
		var used = new HashSet<int>();

		for (var vertex = 0; vertex < skins.BoneCounts.Length; vertex++)
			used.UnionWith(At(skins, vertex).Keys);

		return used;
	}

	public static Dictionary<int, double> At(SkinTable skins, int vertex)
	{
		var bones = skins.BonesOf(vertex);
		var weights = skins.WeightsOf(vertex);
		var at = new Dictionary<int, double>();

		for (var i = 0; i < bones.Length; i++)
		{
			if (weights[i] > BoneVotes.NoWeight)
				at[bones[i]] = at.GetValueOrDefault(bones[i]) + weights[i];
		}

		return at;
	}

	public static int? Best(Dictionary<int, double> scores) =>
		scores.Where(s => s.Value > 0).OrderByDescending(s => s.Value).ThenBy(s => s.Key).Select(s => (int?)s.Key).FirstOrDefault();
}
