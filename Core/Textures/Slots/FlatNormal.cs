namespace ZZMI_Hub.Core.Textures.Slots;

public static class FlatNormal
{
	public const double Tolerance = 0.03;
	public const double MinShare = 0.995;

	public static bool IsFlat(TextureFeatures features) => features.NeutralShare >= MinShare || IsEmpty(features);

	public static bool IsEmpty(TextureFeatures features) => features.HighestColour == 0 || features.HighestAlpha == 0;

	internal static bool IsNeutral(byte level) => Math.Abs(level / LevelCounts.MaxLevelScale - TextureFeatures.Middle) <= Tolerance;
}
