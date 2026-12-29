using ZZMI_Hub.Core.Textures.Slots;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal static class PairSlots
{
	private const string LightMap = "LightMap";
	private const string MaterialMap = "MaterialMap";

	public static List<SlotTexture> Order(SlotRun run, List<SlotTexture> textures)
	{
		var pair = run.ChecksFiles ? Shared(textures) : null;
		if (pair is null || run.Samples.OfForSlots(pair[0]) is not { } first || run.Samples.OfForSlots(pair[1]) is not { } second)
			return textures;

		return Rules.OrderPair(first, second) switch
		{
			PairOrder.FirstIsLightMap => Assign(textures, pair[0], pair[1]),
			PairOrder.SecondIsLightMap => Assign(textures, pair[1], pair[0]),
			_ => textures,
		};
	}

	public static List<string>? Shared(List<SlotTexture> textures)
	{
		if (textures.Any(t => t.Register is not null && IsPairSlot(t.Slot)))
			return null;

		var lightMaps = ResourcesOf(textures, LightMap);
		var materialMaps = ResourcesOf(textures, MaterialMap);

		var sharedPair = lightMaps.Count == 2 && materialMaps.Count == 2
			&& lightMaps.All(r => materialMaps.Contains(r, StringComparer.OrdinalIgnoreCase));

		return sharedPair ? lightMaps : null;
	}

	private static List<string> ResourcesOf(List<SlotTexture> textures, string slot) =>
		textures.Where(t => t.Slot == slot).Select(t => t.Resource).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

	private static bool IsPairSlot(string slot) => slot is LightMap or MaterialMap;

	private static List<SlotTexture> Assign(List<SlotTexture> textures, string lightMap, string materialMap) =>
		textures.Where(t => t.Slot != LightMap && t.Slot != MaterialMap
			|| t.Resource.Equals(t.Slot == LightMap ? lightMap : materialMap, StringComparison.OrdinalIgnoreCase)).ToList();
}
