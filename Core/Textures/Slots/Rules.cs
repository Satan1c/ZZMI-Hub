using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Slots;

public static partial class Rules
{
	public const double NormalMaxSpread = 0.2;
	public const double NormalMaxMeanOffset = 0.08;

	public static SlotHint Hint(DdsHeader header, TextureFeatures features)
	{
		if (!header.IsSrgb && LooksLikeNormalMap(features))
			return new SlotHint(TextureSlot.NormalMap);

		return header.IsSrgb ? new SlotHint(TextureSlot.Diffuse) : SlotHint.Unknown;
	}

	private static bool LooksLikeNormalMap(TextureFeatures features) =>
		features.CentreSpread < NormalMaxSpread
		&& Math.Abs(features.Red.Mean - TextureFeatures.Middle) < NormalMaxMeanOffset
		&& Math.Abs(features.Green.Mean - TextureFeatures.Middle) < NormalMaxMeanOffset;
}
