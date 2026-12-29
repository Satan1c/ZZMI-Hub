namespace ZZMI_Hub.Core.Textures.Dds;

public static class Limits
{
	public const int MaxSide = 32768;
	public const long MaxSampledBytes = 64L * 1024 * 1024;

	public static bool Reaches(DdsHeader header, long fileLength) =>
		header.Width is >= 1 and <= MaxSide && header.Height is >= 1 and <= MaxSide
		&& TextureLayout.TopLevelEnd(header) is { } end && end <= fileLength;
}
