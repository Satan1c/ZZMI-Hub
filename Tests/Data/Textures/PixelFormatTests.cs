using System.Security.Cryptography;
using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Tests.Data.Textures;

[Trait("Area", "Data")]
public sealed class PixelFormatTests
{
	private const string RedAndBlue = "00f81f00e4e4e4e4";
	private const string BlueAndRed = "1f0000f8e4e4e4e4";
	private const string FourColours = "ff0000ff0000ffffaa0055ff5500aaff";
	private const string FourColoursFromBlue = "0000ffffff0000ff5500aaffaa0055ff";
	private const string ThreeColoursAndNone = "0000ffffff0000ff7f007fff00000000";

	public static TheoryData<int, string, string> Bc7Blocks => [.. DecodedBlocks.Bc7.Select(block => (block.Mode, block.Block, block.Rgba))];

	public static TheoryData<int, string, string> Bc6HBlocks => [.. DecodedBlocks.Bc6H.Select(block => (block.Mode, block.Block, block.Rgba))];

	[Theory]
	[InlineData(28, "01020304")]
	[InlineData(29, "01020304")]
	[InlineData(87, "03020104")]
	[InlineData(88, "03020104")]
	[InlineData(91, "03020104")]
	[InlineData(93, "03020104")]
	public void Plain_pixels_are_read_in_the_order_of_their_format(int format, string pixel) =>
		Assert.Equal(pixel, TextureFile.Pixels(TextureFile.Dx10(format, 1, 1, [1, 2, 3, 4])));

	[Theory]
	[InlineData(0xffu, "01020304")]
	[InlineData(0xff0000u, "03020104")]
	public void Plain_pixels_of_an_old_header_are_read_in_the_order_of_its_masks(uint redMask, string pixel) =>
		Assert.Equal(pixel, TextureFile.Pixels(TextureFile.Masked(32, redMask, 1, 1, [1, 2, 3, 4])));

	[Theory]
	[InlineData(28, false)]
	[InlineData(29, true)]
	[InlineData(87, false)]
	[InlineData(88, false)]
	[InlineData(91, true)]
	[InlineData(93, true)]
	[InlineData(71, false)]
	[InlineData(72, true)]
	[InlineData(77, false)]
	[InlineData(78, true)]
	[InlineData(95, false)]
	[InlineData(98, false)]
	[InlineData(99, true)]
	public void Colour_textures_are_told_by_their_format(int format, bool isColour) =>
		Assert.Equal(isColour, DdsHeader.Parse(TextureFile.Dx10(format, 4, 4, []))?.IsSrgb);

	[Theory]
	[InlineData(71)]
	[InlineData(72)]
	public void Bc1_blocks_blend_two_colours(int format)
	{
		Assert.Equal(FourColours, FirstRow(TextureFile.Dx10(format, 4, 4, Bytes(RedAndBlue))));
		Assert.Equal(ThreeColoursAndNone, FirstRow(TextureFile.Dx10(format, 4, 4, Bytes(BlueAndRed))));
	}

	[Theory]
	[InlineData(77)]
	[InlineData(78)]
	public void Bc3_blocks_always_blend_four_colours(int format)
	{
		Assert.Equal(FourColours, FirstRow(TextureFile.Dx10(format, 4, 4, [.. new byte[8], .. Bytes(RedAndBlue)])));
		Assert.Equal(FourColoursFromBlue, FirstRow(TextureFile.Dx10(format, 4, 4, [.. new byte[8], .. Bytes(BlueAndRed)])));
	}

	[Fact]
	public void Compressed_files_with_an_old_header_are_read()
	{
		Assert.Equal(ThreeColoursAndNone, FirstRow(TextureFile.FourCc("DXT1", 4, 4, Bytes(BlueAndRed))));
		Assert.Equal(FourColoursFromBlue, FirstRow(TextureFile.FourCc("DXT5", 4, 4, [.. new byte[8], .. Bytes(BlueAndRed)])));
	}

	[Theory]
	[MemberData(nameof(Bc7Blocks))]
	public void Bc7_blocks_look_as_in_other_programs(int mode, string block, string pixels)
	{
		_ = mode;

		Assert.Equal(pixels, TextureFile.Pixels(TextureFile.Dx10(98, 4, 4, Bytes(block))));
	}

	[Theory]
	[MemberData(nameof(Bc6HBlocks))]
	public void Bc6h_blocks_look_as_in_other_programs(int mode, string block, string pixels)
	{
		_ = mode;

		Assert.Equal(pixels, TextureFile.Pixels(TextureFile.Dx10(95, 4, 4, Bytes(block))));
	}

	[Fact]
	public void Bc7_blocks_of_every_shape_look_as_in_other_programs()
	{
		var shapes = Enumerable.Range(0, 64).ToList();
		var blocks = shapes.Select(shape => Shaped(mode: 1, shape)).Concat(shapes.Select(shape => Shaped(mode: 2, shape)));

		var pixels = TextureFile.Pixels(TextureFile.Dx10(98, 512, 4, [.. blocks.SelectMany(block => block)]));

		Assert.Equal("4060fddaa469b18d58de1597a3f143649ee9e79f74eb81ac33b5bacb813e0ea0", Convert.ToHexStringLower(SHA256.HashData(Bytes(pixels))));
	}

	[Theory]
	[InlineData(98, "00000000000000000000000000000000", "00000000")]
	[InlineData(95, "13000000000000000000000000000000", "000000ff")]
	public void A_block_of_no_known_mode_is_black(int format, string block, string pixel) =>
		Assert.StartsWith(pixel, TextureFile.Pixels(TextureFile.Dx10(format, 4, 4, Bytes(block))));

	private static byte[] Shaped(int mode, int shape)
	{
		var block = Bytes(DecodedBlocks.Bc7[mode].Block);
		var bits = 1 << mode | shape << (mode + 1) | block[1] << 8 & 0xfe00;
		block[0] = (byte)bits;
		block[1] = (byte)(bits >> 8);

		return block;
	}

	private static string FirstRow(byte[] file) => TextureFile.Pixels(file)[..32];

	private static byte[] Bytes(string hex) => Convert.FromHexString(hex);
}
