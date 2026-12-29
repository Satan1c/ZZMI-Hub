using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Slots;

public static partial class Rules
{
	public const double GlowMinBlackShare = 0.86;

	public static Register7Verdict Register7(DdsHeader header, TextureFeatures features)
	{
		var glowLike = features.BlackShare >= GlowMinBlackShare;

		if (header.IsSrgb && glowLike)
			return Register7Verdict.Glow;

		return !header.IsSrgb && !glowLike ? Register7Verdict.MaterialMap : Register7Verdict.Undecided;
	}
}
