using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Textures.Slots;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal sealed class InvertedPairs
{
	private readonly Dictionary<ModContext, Samples> _samples = [];

	public bool Contains(NamedPair pair)
	{
		var samples = SamplesOf(pair.Mod);

		return samples.OfForSlots(pair.Light.Name) is { } light
			&& samples.OfForSlots(pair.Material.Name) is { } material
			&& Rules.OrderPair(light, material) == PairOrder.SecondIsLightMap;
	}

	private Samples SamplesOf(ModContext mod)
	{
		if (!_samples.TryGetValue(mod, out var samples))
			_samples[mod] = samples = new Samples(new TextureFiles(mod));

		return samples;
	}
}
