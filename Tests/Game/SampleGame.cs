using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tests.Game;

internal static partial class SampleGame
{
	private const string SharedDiffuse = "5a000a03";
	private const string SharedLightMap = "5a000a05";

	public static readonly FixerDatabase Database = new()
	{
		Characters = [Nova(), Vega(), Lyra(), Mira(), Kira(), Orla(), Pell(), Zora(), Tova(), Ines(), Rhea(), RheaGala()],
		SharedHashes = [SharedLightMap, SharedHair + "0000", SharedLodFace + "0000"],
	};

	public static readonly IReadOnlyList<GlowRegister> Glow =
	[
		new("Nova Body", 7, "GlowGradient"),
		new("Nova Body", 8, "WengineFx"),
		new("Nova BodyB", 7, "GlowMap"),
		new("Nova Hair", 7, "GlowMap"),
	];

	private static CharacterHistory Nova() => new()
	{
		Name = "Nova",
		Versions =
		[
			Version(0, [NovaBody("1a01", Textures("1a010c")), .. NovaHead()]),
			Version(1, [NovaBody("1a01", [.. Textures("1a010c", 3, 4), Texture("LightMap", "1a010c06"), Texture("MaterialMap", "1a010c05")]), .. NovaHead()]),
			Version(2, [NovaBody("1a00", Textures("1a000c")), .. NovaHead()]),
		],
		Lods = [new LodLevel { Level = 1, Components = [Component("Body", "1a10", Part("A", 0, 60, Textures("1a100a")), Part("B", 60, 30, Textures("1a100b")))] }],
	};

	private static ComponentSnapshot NovaBody(string textures, List<TextureSlot> partC) =>
		Component("Body", "1a00", Part("A", 0, 300, Textures(textures + "0a")), Part("B", 300, 600, Textures(textures + "0b")), Part("C", 900, 90, partC));

	private static ComponentSnapshot[] NovaHead() =>
	[
		Component("Hair", "1b00", Part("A", 0, 120, Textures("1b000a")), Part("B", 120, 30, [])),
		Component("Face", "1c00", Part("A", 0, 150, Textures("1c000a", 3, 5)), Part("B", 150, 60, [])),
	];

	private static CharacterHistory Vega() => new()
	{
		Name = "Vega",
		Versions =
		[
			Version(0, Component("Body", "2a01", Part("A", 0, 240, Textures("2a000a")), Part("B", 240, 60, Textures("2a000b"))), VegaFace()),
			Version(1, Component("Body", "2a00", Part("A", 0, 270, Textures("2a000a")), Part("B", 270, 60, Textures("2a000b"))), VegaFace()),
		],
	};

	private static ComponentSnapshot VegaFace() => Component("Face", "2c00", Part("A", 0, 150, Textures("2c000a", 3, 4, 5)));

	private static CharacterHistory Lyra() => new()
	{
		Name = "Lyra",
		Versions =
		[
			Version(0,
				Component("Body", "3a00",
					Part("A", 0, 300, [Texture("Diffuse", SharedDiffuse), Texture("NormalMap", "3a000a04"), Texture("LightMap", SharedLightMap), Texture("MaterialMap", "3a000a06")]),
					Part("B", 300, 90, [.. Textures("3a000b", 3, 4), Texture("LightMap", "3a000b05"), Texture("MaterialMap", "3a000b05")])),
				Component("Hair", "3b00", Part("A", 0, 120, Textures("3b000a"))),
				Component("Glasses", "3d00", Part("A", 0, 30, Textures("3b000a")))),
		],
		Textures = SharedPictures(0x0f0f0f0f0f0f0f0f, 0xcccc3333cccc3333),
	};

	private static CharacterHistory Mira() => new()
	{
		Name = "Mira",
		Versions =
		[
			Version(0,
				Component("Body", "4a00", Part("A", 0, 210, [Texture("Diffuse", SharedDiffuse), Texture("LightMap", SharedLightMap), Texture("Noise", "4a000a02")])),
				WithoutGeometry("Face", "4c00", Part("A", 0, 180, Textures("4c000a", 3, 5)), Part("B", 180, 70, Textures("4c000b", 3, 5)))),
		],
		Textures = SharedPictures(0x3c3c3c3cc3c3c3c3, 0x9696696969699696),
	};

	private static Dictionary<string, Dictionary<string, TextureTraits>> SharedPictures(ulong diffuse, ulong lightMap) =>
		new() { ["Body"] = new() { [SharedDiffuse] = Traits(diffuse, "BC7_UNORM_SRGB"), [SharedLightMap] = Traits(lightMap, "BC7_UNORM") } };

	private static CharacterVersion Version(int index, params ComponentSnapshot[] components) =>
		new() { Index = index, Date = new DateOnly(2025, 1 + index, 1), Components = [.. components] };

	private static ComponentSnapshot Component(string name, string prefix, params PartSnapshot[] parts) => new()
	{
		Name = name,
		Ib = prefix + "0000",
		Position = prefix + "0001",
		Blend = prefix + "0002",
		Texcoord = prefix + "0003",
		Draw = prefix + "0004",
		Parts = [.. parts],
		Layouts = new LayoutSet
		{
			Position = ["POSITION0:R32G32B32_FLOAT", "NORMAL0:R32G32B32_FLOAT", "TANGENT0:R32G32B32A32_FLOAT"],
			Blend = ["BLENDWEIGHTS0:R32G32B32A32_FLOAT", "BLENDINDICES0:R32G32B32A32_UINT"],
			Texcoord = ["COLOR0:R8G8B8A8_UNORM", "TEXCOORD0:R16G16_FLOAT"],
		},
	};

	private static ComponentSnapshot WithoutGeometry(string name, string prefix, params PartSnapshot[] parts) =>
		new() { Name = name, Ib = prefix + "0000", Blend = prefix + "0002", Parts = [.. parts] };

	private static PartSnapshot Part(string letter, int first, int count, List<TextureSlot> textures) =>
		new() { Class = letter, Classified = true, FirstIndex = first, IndexCount = count, Textures = textures };

	private static List<TextureSlot> Textures(string prefix, params int[] registers) =>
		[.. MainTextures.Slots.Where(slot => registers.Length == 0 || registers.Contains(slot.Key)).Select(slot => Texture(slot.Value, $"{prefix}{slot.Key:x2}"))];

	private static TextureSlot Texture(string slot, string hash) => new() { Slot = slot, Hash = hash };
}