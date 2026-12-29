using ZZMI_Hub.Core.Textures.Dds;
using ZZMI_Hub.Core.Textures.Slots;
using SlotRules = ZZMI_Hub.Core.Textures.Slots.Rules;

namespace ZZMI_Hub.Tests.Data.Textures;

[Trait("Area", "Data")]
public sealed class TextureKindTests
{
	private const int Linear = 28;
	private const int Srgb = 29;
	private const int Side = 4;

	[Theory]
	[InlineData(128, 128, 255, 255, true)]
	[InlineData(0, 0, 0, 255, true)]
	[InlineData(90, 200, 255, 0, true)]
	[InlineData(90, 200, 255, 255, false)]
	public void A_normal_map_that_changes_nothing_is_flat(byte red, byte green, byte blue, byte alpha, bool flat) =>
		Assert.Equal(flat, FlatNormal.IsFlat(TextureFile.Features(Filled(Linear, red, green, blue, alpha))!));

	[Fact]
	public void Two_textures_that_look_alike_are_not_told_apart()
	{
		var features = TextureFile.Features(Filled(Linear, 200, 40, 0, 255))!;

		Assert.Equal(PairOrder.Abstain, SlotRules.OrderPair(features, features));
	}

	[Theory]
	[InlineData(Srgb, 0, Register7Verdict.Glow)]
	[InlineData(Linear, 200, Register7Verdict.MaterialMap)]
	[InlineData(Linear, 0, Register7Verdict.Undecided)]
	[InlineData(Srgb, 200, Register7Verdict.Undecided)]
	public void Only_a_mostly_black_colour_texture_is_a_glow_map(int format, byte level, Register7Verdict expected)
	{
		var file = Filled(format, level, level, level, 255);

		Assert.Equal(expected, SlotRules.Register7(DdsHeader.Parse(file)!, TextureFile.Features(file)!));
	}

	private static byte[] Filled(int format, params byte[] pixel) =>
		TextureFile.Dx10(format, Side, Side, [.. Enumerable.Repeat(pixel, Side * Side).SelectMany(bytes => bytes)]);
}
