using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tests.Game;

internal static partial class SampleGame
{
	private const string SharedHair = "cb01";

	private static CharacterHistory Rhea() => new()
	{
		Name = "Rhea",
		Versions = [Version(0, RheaBody("ca00", "ca010a"), RheaHair(SharedHair), RheaShoes()), Version(1, RheaBody("ca00", "ca000a"), RheaHair(SharedHair), RheaShoes())],
		Textures = RheaPictures(0x3333cccc3333cccc),
	};

	private static CharacterHistory RheaGala() => new()
	{
		Name = "RheaGala",
		Versions = [Version(0, RheaBody("cc00", "cc010a"), RheaHair(SharedHair), RheaShoes()), Version(1, RheaBody("cc00", "ca000a"), RheaHair("cb00"), RheaShoes())],
		Textures = RheaPictures(0x9999666699996666),
	};

	private static ComponentSnapshot RheaBody(string prefix, string textures) =>
		Component("Body", prefix, Part("A", 0, 60, Textures(textures, 3)));

	private static ComponentSnapshot RheaHair(string prefix) => Component("Hair", prefix, Part("A", 0, 90, Textures(prefix + "0a")));

	private static ComponentSnapshot RheaShoes() => Component("Shoes", "cd00", Part("A", 0, 45, Textures("cd000a", 3, 4)));

	private static Dictionary<string, Dictionary<string, TextureTraits>> RheaPictures(ulong shoesNormalMap) => new()
	{
		["Shoes"] = new()
		{
			["cd000a03"] = Traits(0x0123456789abcdef, "BC7_UNORM_SRGB"),
			["cd000a04"] = Traits(shoesNormalMap, "BC7_UNORM"),
		},
		["Body"] = new()
		{
			["ca010a03"] = Traits(0xfedcba9876543210, "BC7_UNORM_SRGB"),
			["ca000a03"] = Traits(0x1e2d3c4b5a697887, "BC7_UNORM_SRGB"),
		},
	};
}
