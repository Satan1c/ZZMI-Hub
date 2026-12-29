using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods.Bones;

internal static class Drops
{
	public static List<int> Of(SkinTable lod0, SkinTable lod)
	{
		var kept = Weights.Used(lod);

		return [.. Weights.Used(lod0).Where(bone => !kept.Contains(bone)).Order()];
	}
}
