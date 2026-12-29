using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tests.Game;

internal static partial class SampleGame
{
	private const string LightMapOfTwoParts = "ba000005";

	private static CharacterHistory Ines() => new()
	{
		Name = "Ines",
		Versions =
		[
			Version(0,
				Component("Body", "ba00",
					Part("A", 0, 300, [.. Textures("ba000a", 3, 4, 6), Texture("LightMap", LightMapOfTwoParts)]),
					Part("B", 300, 90, [.. Textures("ba000b", 3, 4, 6), Texture("LightMap", LightMapOfTwoParts)]),
					Part("C", 390, 60, [.. Textures("ba000c", 3), Texture("LightMap", SharedLightMap)]),
					Part("D", 450, 30, Textures("ba000d", 3, 5)),
					Part("E", 480, 30, [.. Textures("ba000e", 3), Texture("LightMap", SharedLightMap)])),
				Component("Hair", "bb00", Part("A", 0, 120, Textures("bb000a")), Part("B", 120, 30, [])),
				Component("Glasses", "bd00",
					Part("A", 0, 30, [Texture("Diffuse", "ba000a03"), Texture("NormalMap", "bd000a04")]),
					Part("B", 30, 60, Textures("bd000b", 3, 5)),
					Part("C", 90, 60, Textures("bd000c", 3, 5)))),
		],
		Lods = [new LodLevel { Level = 1, Components = [Component("Body", "ba10", Part("A", 0, 60, Textures("ba000a", 3)), Part("B", 60, 30, Textures("ba000b", 3)))] }],
		Textures = new()
		{
			["Body"] = new()
			{
				[LightMapOfTwoParts] = Traits(0x2468ace013579bdf, "BC7_UNORM"),
				["ba000a03"] = Traits(0x0123456789abcdef, "BC7_UNORM_SRGB"),
				["ba000a04"] = Traits(0x3333cccc3333cccc, "BC7_UNORM"),
				["ba000a06"] = Traits(0x55555555aaaaaaaa, "BC7_UNORM"),
				["ba000b03"] = Traits(0xfedcba9876543210, "BC7_UNORM_SRGB"),
				["ba000b04"] = Traits(0x9999666699996666, "BC7_UNORM"),
				["ba000b06"] = Traits(0xaaaa5555aaaa5555, null),
				["ba000d03"] = Traits(0x5a5aa5a55a5aa5a5, "BC7_UNORM"),
				["ba000d05"] = Traits(0x5a5aa5a55a5aa5a4, "BC7_UNORM"),
				["ba000e03"] = Traits(0xffffffffffffffff, "BC7_UNORM_SRGB"),
				[SharedLightMap] = Traits(0xf0f0f0f00f0f0f0f, "BC7_UNORM"),
			},
			["Hair"] = new()
			{
				["bb000a03"] = Traits(0x1e2d3c4b5a697887, "BC7_UNORM_SRGB"),
				["bb000a04"] = Traits(0x6666999966669999, "BC7_UNORM"),
				["bb000a05"] = Traits(0x5a5a5a5aa5a5a5a5, "BC7_UNORM"),
				["bb000a06"] = Traits(0xc3c3c3c33c3c3c3c, "BC7_UNORM"),
			},
			["Glasses"] = new()
			{
				["bd000b03"] = Traits(0x1248124812481248, "BC7_UNORM_SRGB"),
				["bd000b05"] = Traits(0x1248124812481248, "BC7_UNORM"),
				["bd000c03"] = Traits(0x8421842184218421, null),
				["bd000c05"] = Traits(0x8421842184218421, "BC7_UNORM"),
			},
		},
	};

	private static Dictionary<string, Dictionary<string, TextureTraits>> Diffuses(string component, params (string Hash, ulong Dhash)[] pictures) =>
		new() { [component] = pictures.ToDictionary(p => p.Hash, p => Traits(p.Dhash, "BC7_UNORM_SRGB")) };

	private static TextureTraits Traits(ulong dhash, string? format) => new() { Dhash = dhash, Format = format };
}
