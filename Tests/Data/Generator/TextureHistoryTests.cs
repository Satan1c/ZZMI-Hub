using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class TextureHistoryTests
{
	private static readonly GeneratedData Data = new(Fill);

	private static void Fill(DataGenerator data)
	{
		data.Version("Updated", "2024-01-10", Hair("""{"d0d00001": {"dhash": "1f", "format": "BC7_UNORM"}}"""));
		data.Version("Updated", "2024-02-10", Hair("""{"d0d00001": {"dhash": "2F", "format": "BC7_UNORM_SRGB"}}"""));

		data.Version("Kept", "2024-01-10", Hair("""
			{
				"d0d00001": {"dhash": "aa79f0b24de8707d", "format": "BC7_UNORM"},
				"d0d00002": {"dhash": "2", "format": "BC7_UNORM"},
				"d0d00003": {"dhash": "3", "format": "BC7_UNORM"}
			}
			"""));
		data.Version("Kept", "2024-02-10", Hair("""{"d0d00001": {"dhash": null}, "d0d00002": {"dhash": "0000000000000000", "format": "BC1_UNORM"}, "d0d00003": {"dhash": "4"}}"""));

		data.Version("Separate", "2024-01-10", Hair("""{"d0d00001": {"dhash": "1"}}"""), new DumpedComponent("Face", 2) { Traits = """{"D0D00001": {"dhash": "2"}}""" });

		var malformed = Hair("""
			{
				"d0d00009": {"dhash": "9"},
				"d0d00001": {"dhash": "not a dhash", "format": "BC7_UNORM"},
				"d0d00002": 5,
				"d0d0": {"dhash": "1"},
				"no hash!": {"dhash": "1"},
				"d0d00004": {},
				"d0d00005": {"dhash": "5"}
			}
			""");
		data.Version("Malformed", "2024-01-10", malformed);
		data.Version("Malformed", "2024-02-10", malformed with { Seed = 2 });
	}

	[Fact]
	public void The_newest_values_win_and_make_no_version_of_their_own()
	{
		Assert.Equal(new TextureTraits { Dhash = 0x2f, Format = "BC7_UNORM_SRGB" }, Data["Updated"].Textures["Hair"]["d0d00001"]);
		Assert.Single(Data["Updated"].Versions);
	}

	[Theory]
	[InlineData("d0d00001", 0xaa79f0b24de8707d, "BC7_UNORM")]
	[InlineData("d0d00002", 2, "BC1_UNORM")]
	[InlineData("d0d00003", 4, "BC7_UNORM")]
	public void A_value_the_newest_version_does_not_know_stays_the_older_one(string hash, ulong dhash, string format) =>
		Assert.Equal(new TextureTraits { Dhash = dhash, Format = format }, Data["Kept"].Textures["Hair"][hash]);

	[Fact]
	public void Two_components_may_have_different_images_under_one_hash()
	{
		var textures = Data["Separate"].Textures;

		Assert.Equal((1ul, 2ul), (textures["Hair"]["d0d00001"].Dhash, textures["Face"]["d0d00001"].Dhash));
	}

	[Fact]
	public void Malformed_entries_are_left_out_alone_and_named()
	{
		var textures = Data["Malformed"].Textures["Hair"];

		Assert.Equal(["d0d00001", "d0d00005", "d0d00009"], textures.Keys);
		Assert.Equal(new TextureTraits { Format = "BC7_UNORM" }, textures["d0d00001"]);
		Assert.All(["not a dhash", "d0d00002", "\"d0d0\"", "no hash!"], problem => Assert.Contains(problem, Data.Progress));
	}

	[Fact]
	public void A_problem_that_stays_is_named_once() =>
		Assert.Single(Data.Progress.Split('\n'), line => line.Contains("not a dhash", StringComparison.Ordinal));

	private static DumpedComponent Hair(string traits) => new("Hair", 1) { Traits = traits };
}
