using System.Security.Cryptography;
using System.Text;

namespace ZZMI_Hub.Tests.Data.Textures;

[Trait("Area", "Data")]
public sealed class SampledPixelsTests
{
	private const int Rgba = 28;
	private const int Bgra = 87;
	private const int Bc1 = 71;
	private const int Bc3 = 77;
	private const int Bc6H = 95;
	private const int Bc7 = 98;

	private const int AnyMode = -1;
	private const int NoMode = 8;

	private static readonly (int Width, int Height, int MaxSize)[] Sizes =
	[
		(1, 1, 512), (64, 64, 512), (61, 37, 512), (3, 130, 512),
		(126, 63, 64), (130, 66, 50), (200, 121, 50), (333, 77, 64), (77, 333, 60), (400, 400, 10),
	];

	public static TheoryData<int, int, string> Checksums =>
	[
		(Rgba, AnyMode, "a17f1a987f4a0bb1152c973c0c6adcfb62cd8181759c26f9b833099e98d91281"),
		(Bgra, AnyMode, "ab1a390ef9efb08b77e340c9a44eb75e71048f44a90a63287b35a0bb80cb2d11"),
		(Bc1, AnyMode, "c10ecfa947ab07a1b57418620b323b913af30a783c2ecc018235f4ebe319dfe8"),
		(Bc3, AnyMode, "ab89f92d1ad8e95136e89d3c2966e80800fc2f73cd6131f673e5e63485d7f3f1"),
		(Bc6H, AnyMode, "49e4db89b33d7ef2189669fd62d5496920f5faee2c606365838f1d9aa7ac0b36"),
		(Bc7, 0, "6f160ba6ea7e6beaf7f66fed5368051d64231e980c4c9105420951defd5077af"),
		(Bc7, 1, "4ddcc4249451a6b70daeb72a025e01589d78cc48d372b7c6e734dd0efaa5e024"),
		(Bc7, 2, "ba70cf5ed5911a7947b6814571360dd163f4dcc3dbfd29894726ee2bbdaeab9c"),
		(Bc7, 3, "498880773812feacae4983da627a6b3b3843430394cfe583066006ccde80757e"),
		(Bc7, 4, "92400eaccf7b83ca877b35ac87cb1fdd8b8b963ff776319ed941119731c61c50"),
		(Bc7, 5, "6613510f40ac31bc3cdae37b0935e910d97ca7204d6df7fa35bc1eef54664a74"),
		(Bc7, 6, "2e93878f5c27536a7c7ac7b567c46f4c41e0245dce0e9d88931144599212d9c7"),
		(Bc7, 7, "b7deb11f3b2bacbb5489dd7b0c24321ff8bf2d1cafbca933c4602fc6cd01d3b7"),
		(Bc7, NoMode, "5a98098b2dcc9b2e2698844ffd673bce5fca37e032da407cc5e38bcf070f9747"),
	];

	[Theory]
	[MemberData(nameof(Checksums))]
	public void Every_grid_takes_the_same_pixels_as_before(int format, int mode, string checksum)
	{
		var pixels = Sizes.Select(size => $"{size}: {TextureFile.Pixels(Random(format, mode, size.Width, size.Height), size.MaxSize)}\n");

		Assert.Equal(checksum, Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(string.Concat(pixels)))));
	}

	[Theory]
	[InlineData(Rgba)]
	[InlineData(Bgra)]
	[InlineData(Bc1)]
	[InlineData(Bc3)]
	[InlineData(Bc6H)]
	[InlineData(Bc7)]
	public void A_file_that_misses_its_last_byte_is_no_picture(int format)
	{
		var file = Random(format, AnyMode, 61, 37);

		Assert.NotNull(TextureFile.Open(file));
		Assert.Null(TextureFile.Open(file[..^1]));
	}

	private static byte[] Random(int format, int mode, int width, int height)
	{
		var pixels = RandomBytes(PixelBytes(format, width, height));

		for (var block = 0; mode != AnyMode && block < pixels.Length; block += 16)
			pixels[block] = WithMode(pixels[block], mode);

		return TextureFile.Dx10(format, width, height, pixels);
	}

	private static int PixelBytes(int format, int width, int height)
	{
		var blocks = ((width + 3) / 4) * ((height + 3) / 4);

		return format switch
		{
			Rgba or Bgra => width * height * 4,
			Bc1 => blocks * 8,
			_ => blocks * 16,
		};
	}

	private static byte WithMode(byte first, int mode) => (byte)((first | 1) << mode);

	private static byte[] RandomBytes(int count)
	{
		var bytes = new byte[count];
		var state = 1UL;

		for (var i = 0; i < count; i++)
		{
			state = state * 6364136223846793005 + 1442695040888963407;
			bytes[i] = (byte)(state >> 56);
		}

		return bytes;
	}
}
