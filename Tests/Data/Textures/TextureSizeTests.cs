using ZZMI_Hub.Core.Textures.Dds;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Data.Textures;

[Trait("Area", "Data")]
public sealed class TextureSizeTests : IDisposable
{
	private const int Rgba = 28;
	private const int Bc1 = 71;
	private const int Bc7 = 98;

	private const string Red = "ff0000ff";
	private const string Blue = "0000ffff";

	private static readonly byte[] RedBlock = [0x00, 0xf8, 0x00, 0x00, 0, 0, 0, 0];
	private static readonly byte[] BlueBlock = [0x1f, 0x00, 0x00, 0x00, 0, 0, 0, 0];

	private readonly TempFolder _folder = new();

	[Fact]
	public void Every_pixel_comes_from_the_block_it_lies_in()
	{
		var file = TextureFile.Dx10(Bc1, 8, 8, [.. RedBlock, .. BlueBlock, .. BlueBlock, .. RedBlock]);

		var pixels = TextureFile.Pixels(file);

		Assert.Equal([Red, Blue, Blue, Red], [At(pixels, 3), At(pixels, 4), At(pixels, 4 * 8), At(pixels, 7 * 8 + 7)]);
	}

	[Fact]
	public void A_size_that_is_no_multiple_of_four_ends_inside_its_last_blocks()
	{
		var file = TextureFile.Dx10(Bc1, 5, 5, [.. RedBlock, .. BlueBlock, .. BlueBlock, .. RedBlock]);

		var pixels = TextureFile.Pixels(file);

		Assert.Equal(25 * 8, pixels.Length);
		Assert.Equal([Red, Blue, Blue, Red], [At(pixels, 3), At(pixels, 4), At(pixels, 20), At(pixels, 24)]);
	}

	[Fact]
	public void A_large_picture_is_measured_by_every_nth_pixel()
	{
		var pixels = Enumerable.Range(0, 1024 * 2).SelectMany(at => new[] { (byte)(at % 1024 / 2), (byte)(at / 1024), (byte)(at % 2), byte.MaxValue });

		var image = TextureFile.Open(TextureFile.Dx10(Rgba, 1024, 2, [.. pixels]))!;

		Assert.Equal((512, 1), (image.Width, image.Height));
		Assert.All(Enumerable.Range(0, 512), at => Assert.Equal(((byte)at, 0, 0), (image.Value(at, 0), image.Value(at, 1), image.Value(at, 2))));
	}

	[Fact]
	public void The_smaller_copies_after_the_picture_are_not_needed()
	{
		var picture = TextureFile.Dx10(Bc1, 4, 4, RedBlock);

		Assert.Equal(TextureFile.Pixels(picture), TextureFile.Pixels([.. picture, .. BlueBlock]));
	}

	[Fact]
	public void A_file_cut_short_anywhere_is_no_picture()
	{
		var file = TextureFile.Dx10(Bc1, 4, 4, RedBlock);

		Assert.All(Enumerable.Range(0, file.Length), length => Assert.Null(TextureFile.Open(file[..length])));
	}

	[Fact]
	public void Other_files_are_no_picture()
	{
		var file = TextureFile.Dx10(Bc1, 4, 4, RedBlock);

		Assert.Null(TextureFile.Open([.. "PNG "u8, .. file[4..]]));
		Assert.Null(TextureFile.Open([.. file[..4], 0, .. file[5..]]));
	}

	public static TheoryData<byte[]> Unknown =>
	[
		TextureFile.Dx10(96, 4, 4, new byte[64]),
		TextureFile.FourCc("DXT3", 4, 4, new byte[64]),
		TextureFile.Masked(24, 0xff, 4, 4, new byte[64]),
		TextureFile.Masked(32, 0xff, 4, 4, new byte[64], flags: 0),
	];

	[Theory]
	[MemberData(nameof(Unknown))]
	public void A_format_the_app_does_not_know_is_no_picture(byte[] file) => Assert.Null(TextureFile.Open(file));

	[Theory]
	[InlineData(Rgba, 0, 4)]
	[InlineData(Rgba, 4, -1)]
	[InlineData(Rgba, 1 << 30, 1)]
	[InlineData(Rgba, 1 << 30, 1 << 16)]
	[InlineData(Rgba, int.MaxValue, int.MaxValue)]
	[InlineData(77, int.MaxValue, 1 << 16)]
	[InlineData(Bc7, 1, int.MaxValue)]
	[InlineData(95, 1 << 30, 1 << 30)]
	public void A_size_that_the_file_cannot_hold_is_no_picture(int format, int width, int height) =>
		Assert.Null(TextureFile.Open(TextureFile.Dx10(format, width, height, new byte[256])));

	[Fact]
	public void Only_a_part_of_a_very_large_file_is_read()
	{
		const int side = 16384;
		var head = TextureFile.Dx10(Bc7, side, side, []);
		using var file = new CountedFile(Path.Combine(_folder.Path, "large.dds"));
		file.Write(head);
		file.SetLength(head.Length + (long)side * side);

		var image = TextureFile.Open(head, file);

		Assert.Equal((512, 512), (image!.Width, image.Height));
		Assert.InRange(file.BytesRead, 1, file.Length / 7);
	}

	public void Dispose() => _folder.Dispose();

	private static string At(string pixels, int pixel) => pixels.Substring(pixel * 8, 8);

	private sealed class CountedFile(string path) : FileStream(path, FileMode.Create, FileAccess.ReadWrite)
	{
		public long BytesRead { get; private set; }

		public override int Read(byte[] buffer, int offset, int count)
		{
			var read = base.Read(buffer, offset, count);
			BytesRead += read;

			return read;
		}
	}
}
