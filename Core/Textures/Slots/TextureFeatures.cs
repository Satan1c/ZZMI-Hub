using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Slots;

public sealed record TextureFeatures
{
	public const int EndTolerance = 2;
	public const int EdgeNoise = 8;
	public const int HardStep = 128;
	public const int TopValues = 16;
	public const double Middle = 0.5;

	public required ChannelFeatures Red { get; init; }

	public required ChannelFeatures Green { get; init; }

	public required double RedHardEdgeRatio { get; init; }

	public required double CentreSpread { get; init; }

	public required double BlackShare { get; init; }

	public required double NeutralShare { get; init; }

	public required byte HighestColour { get; init; }

	public required byte LowestAlpha { get; init; }

	public required byte HighestAlpha { get; init; }

	public static TextureFeatures? Of(DdsHeader header, Stream file, int maxSize = Sampler.DefaultSize)
	{
		var counts = new PixelCounts();

		return Sampler.Read(header, file, counts.Add, maxSize) ? counts.Features() : null;
	}
}
