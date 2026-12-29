using ZZMI_Hub.Core.Textures.Slots;

namespace ZZMI_Hub.Tests.Data.Textures;

[Trait("Area", "Data")]
public sealed class TextureFeaturesTests
{
	private const int Rgba = 28;
	private const int Width = 61;
	private const int Height = 37;

	[Fact]
	public void One_pass_measures_the_same_numbers_as_before()
	{
		var pixels = Enumerable.Range(0, Width * Height).SelectMany(at => Pixel(at % Width, at / Width));

		var expected = new TextureFeatures
		{
			Red = new ChannelFeatures(0.43446879859608883, 0.1435533894550288, 0.32432432432432434, 0.8883473637571998),
			Green = new ChannelFeatures(0.3397777719860651, 0, 0.32432432432432434, 1),
			RedHardEdgeRatio = 0.23529411764705882,
			CentreSpread = 0.3306615637532391,
			BlackShare = 0.24457244129375277,
			NeutralShare = 0.3779353123615419,
			HighestColour = 255,
			LowestAlpha = 200,
			HighestAlpha = 255,
		};

		Assert.Equal(expected, TextureFile.Features(TextureFile.Dx10(Rgba, Width, Height, [.. pixels])));
	}

	private static byte[] Pixel(int x, int y) => y switch
	{
		< 12 => [0, 0, (byte)(x % 4), 255],
		< 24 => [x % 7 < 3 ? (byte)255 : (byte)(100 + 2 * x), (byte)(127 + x % 3), 90, 200],
		_ => [128, (byte)(128 + y % 2), 230, 250],
	};
}
