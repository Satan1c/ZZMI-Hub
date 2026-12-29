using ZZMI_Hub.Core.Textures.Dds;
using ZZMI_Hub.Core.Textures.Slots;
using ZZMI_Hub.Tools.SlotFix.Textures;

namespace ZZMI_Hub.Tools.SlotFix.Glow;

internal sealed class BlackTextures(TextureFiles files, Samples samples)
{
	private const int MaxLevel = 2;
	private const int MinAlpha = 253;

	private readonly Dictionary<string, bool> _verdicts = new(StringComparer.OrdinalIgnoreCase);

	public bool Is(string resource)
	{
		if (!_verdicts.TryGetValue(resource, out var black))
			_verdicts[resource] = black = resource.Equals(ZzmiSlots.EmptyGlowMap, StringComparison.OrdinalIgnoreCase) || Measure(resource);

		return black;
	}

	private bool Measure(string resource) =>
		samples.LookForSlots(resource) is { } look && IsBlack(look.Header.Format, look.Features) && Confirmed(resource, look);

	private bool Confirmed(string resource, TextureLook look)
	{
		var longestSide = Math.Max(look.Header.Width, look.Header.Height);
		if (longestSide <= Sampler.DefaultSize)
			return true;

		var all = files.Sample(resource, look.Header, longestSide);

		return all is null || IsBlack(look.Header.Format, all);
	}

	private static bool IsBlack(TextureFormat format, TextureFeatures features) =>
		features.HighestColour <= MaxLevel && (!HasAlpha(format) || features.LowestAlpha >= MinAlpha);

	private static bool HasAlpha(TextureFormat format) => format is TextureFormat.Bc7 or TextureFormat.Bc6H or TextureFormat.Rgba8 or TextureFormat.Bgra8;
}
