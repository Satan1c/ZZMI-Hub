using ZZMI_Hub.Core.Textures.Dds;
using ZZMI_Hub.Core.Textures.Slots;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal sealed record TextureLook(DdsHeader Header, TextureFeatures Features);

internal sealed class Samples(TextureFiles files)
{
	private const string Noise = "noise";

	private readonly Dictionary<string, TextureLook?> _looks = new(StringComparer.OrdinalIgnoreCase);

	public bool IsNoise(string resource) =>
		resource.Contains(Noise, StringComparison.OrdinalIgnoreCase)
		|| files.PathOf(resource) is { } path && Path.GetFileName(path).Contains(Noise, StringComparison.OrdinalIgnoreCase);

	public TextureLook? LookForSlots(string resource) => IsNoise(resource) ? null : Look(resource);

	public TextureFeatures? OfForSlots(string resource) => LookForSlots(resource)?.Features;

	private TextureLook? Look(string resource)
	{
		if (!_looks.TryGetValue(resource, out var look))
			_looks[resource] = look = files.Look(resource);

		return look;
	}

	public SlotHint Hint(string resource) => LookForSlots(resource) is { } look ? Rules.Hint(look.Header, look.Features) : SlotHint.Unknown;
}
