using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tests.Game;

internal static partial class SampleGame
{
	private const string Color = "COLOR0:R8G8B8A8_UNORM";
	private const string Uv = "TEXCOORD0:R16G16_FLOAT";
	private const string SecondUv = "TEXCOORD1:R16G16_FLOAT";

	private static List<string> PackedBlend => ["BLENDWEIGHTS0:R8G8B8A8_UNORM", "BLENDINDICES0:R8G8B8A8_UINT"];

	private static CharacterHistory Kira() => new()
	{
		Name = "Kira",
		Versions =
		[
			Version(0, [KiraBody("6a02", 60, [Color, Uv], packed: false), KiraHair("6b02", [Color, Uv, SecondUv]), .. KiraBeforeTheUpdate(), Component("Tail", "6f00", Part("A", 0, 15, Textures("6f000a"))), Component("Ribbon", "6602", Part("A", 0, 60, Textures("66020a")))]),
			Version(1, [KiraBody("6a01", 60, [Color, Uv, SecondUv], packed: false), KiraHair("6b01", [Color, Uv]), .. KiraBeforeTheUpdate(), KiraRibbon("Bow", "6601")]),
			Version(2, [KiraBody("6a00", 66, [Color, "TEXCOORD0:R32G32_FLOAT", SecondUv], packed: true), KiraHair("6b00", [Color, Uv]), .. KiraAfterTheUpdate(), KiraRibbon("Knot", "6600")]),
		],
		Transitions =
		[
			Transition(0, Moved("Body", (4, 5), (5, 4)), Moved("Hair"), new ComponentTransition { From = "Ribbon", Targets = [Target("Bow", [Flow("A", "A", 36), Flow("A", "B", 24)])] }),
			Transition(1,
				Moved("Body", (5, 6), (6, 5)),
				Moved("Hair", (1, 2), (2, 1)),
				Moved("Shoes", (0, 1), (1, 0)),
				Moved("Cape", (0, 1), (1, 0)),
				Moved("Badge", (0, 3)),
				new ComponentTransition { From = "Skirt", Targets = [Target("Dress", [Flow("A", "A", 40)])] },
				new ComponentTransition { From = "Bow", Targets = [Target("Knot", [])] }),
		],
		Textures = Diffuses("Shoes", ("6c010a03", 0x1357913579357913), ("6c000a03", 0x2469246924692469)),
	};

	private static ComponentSnapshot[] KiraBeforeTheUpdate()
	{
		var shoes = KiraPiece("Shoes", "6c01");
		shoes.Layouts = null;

		return
		[
			shoes,
			KiraPiece("Cape", "6801").With(BufferRole.Blend, ["BLENDWEIGHT0:R32G32B32A32_FLOAT", "BLENDINDICES0:R32G32B32A32_UINT"]),
			KiraPiece("Badge", "6901").With(BufferRole.Blend, ["BLENDINDICES0:R32_UINT"]),
			KiraPiece("Skirt", "6e01"),
			KiraPiece("Face", "6d00"),
			KiraPiece("Scarf", "6701"),
		];
	}

	private static ComponentSnapshot[] KiraAfterTheUpdate() =>
	[
		KiraPiece("Shoes", "6c00"),
		KiraPiece("Cape", "6800").With(BufferRole.Texcoord, []),
		KiraPiece("Badge", "6900").With(BufferRole.Blend, ["BLENDWEIGHTS0:R32_FLOAT", "BLENDINDICES0:R32_UINT"]),
		KiraPiece("Dress", "6e00").With(BufferRole.Blend, PackedBlend),
		KiraPiece("Face", "6d00"),
		KiraPiece("Scarf", "6700").With(BufferRole.Blend, []),
	];

	private static ComponentSnapshot KiraPiece(string name, string prefix) => Component(name, prefix, Part("A", 0, 45, Textures(prefix + "0a")));

	private static ComponentSnapshot KiraRibbon(string name, string prefix) =>
		Component(name, prefix, Part("A", 0, 36, Textures(prefix + "0a")), Part("B", 36, 24, Textures(prefix + "0b")));

	private static ComponentSnapshot KiraBody(string prefix, int partA, List<string> texcoord, bool packed) =>
		Component("Body", prefix, Part("A", 0, partA, Textures(prefix + "0a")), Part("B", partA, 30, Textures(prefix + "0b")))
			.With(BufferRole.Texcoord, texcoord)
			.With(BufferRole.Blend, packed ? PackedBlend : ["BLENDWEIGHTS0:R32G32B32A32_FLOAT", "BLENDINDICES0:R32G32B32A32_UINT"]);

	private static ComponentSnapshot KiraHair(string prefix, List<string> texcoord) =>
		Component("Hair", prefix, Part("A", 0, 120, Textures("6b000a"))).With(BufferRole.Texcoord, texcoord);

	private static CharacterHistory Orla() => new()
	{
		Name = "Orla",
		Versions =
		[
			Version(0, Component("Body", "7a02", Part("A", 0, 90, Textures("7a020a")), Part("B", 90, 30, [.. Textures("7a020b", 3, 4, 6), Texture("LightMap", SharedLightMap)])), OrlaHair("7c01"), OrlaCloak("7d02"), OrlaBelt()),
			Version(1, [.. OrlaPieces("7a01", "7b01"), OrlaHair("7c01"), OrlaCloak("7d01"), OrlaPiece("Belt", "7f01"), OrlaPiece("Buckle", "7801")]),
			Version(2, [.. OrlaPieces("7a00", "7b00"), OrlaHair("7c00"), .. OrlaCloakPieces(), OrlaPiece("Belt", "7f00")]),
		],
		Transitions =
		[
			Transition(0,
				new ComponentTransition
				{
					From = "Body",
					Targets =
					[
						Target("Body", [Flow("A", "A", 40), Flow("B", "B", 20)], (0, 0, 1), (1, 1, 0.6), (4, 2, 1)),
						Target("Arms", [Flow("A", "A", 20)], (1, 2, 0.4), (2, 0, 1), (3, 1, 1)),
					],
				},
				Moved("Cloak", (1, 2), (2, 1)),
				new ComponentTransition { From = "Belt", Targets = [Target("Belt", [Flow("A", "A", 30)], (0, 0, 1)), Target("Buckle", [Flow("A", "A", 10)], (1, 0, 1))] }),
			Transition(1,
				Moved("Arms", (0, 1), (1, 0)),
				new ComponentTransition
				{
					From = "Cloak",
					Targets =
					[
						Target("Cloak", [Flow("A", "A", 10), Flow("A", "B", 30)], (0, 0, 1), (1, 1, 1)),
						Target("Tassel", [Flow("A", "A", 20)], (2, 0, 1), (3, 1, 1)),
					],
				}),
		],
		Textures = Diffuses("Body", ("7a000a03", 0x4b8d4b8d4b8d4b8d)),
	};

	private static ComponentSnapshot[] OrlaPieces(string body, string arms) =>
	[
		Component("Body", body, Part("A", 0, 60, Textures(body + "0a")), Part("B", 60, 30, Textures(body + "0b"))),
		Component("Arms", arms, Part("A", 0, 45, Textures(arms + "0a"))),
	];

	private static ComponentSnapshot OrlaCloak(string prefix) =>
		Component("Cloak", prefix, Part("A", 0, 75, Textures(prefix + "0a"))).With(BufferRole.Blend, ["BLENDWEIGHT0:R32G32B32A32_FLOAT", "BLENDINDICES0:R32G32B32A32_UINT"]);

	private static ComponentSnapshot[] OrlaCloakPieces() =>
	[
		Component("Cloak", "7d00", Part("A", 0, 15, Textures("7d000a")), Part("B", 15, 45, Textures("7d000b"))).With(BufferRole.Blend, PackedBlend),
		OrlaPiece("Tassel", "7e00"),
	];

	private static ComponentSnapshot OrlaBelt() => OrlaPiece("Belt", "7f02").With(BufferRole.Blend, ["BLENDINDICES0:R32_UINT"]);

	private static ComponentSnapshot OrlaPiece(string name, string prefix) => Component(name, prefix, Part("A", 0, 30, Textures(prefix + "0a")));

	private static ComponentSnapshot OrlaHair(string prefix) => Component("Hair", prefix, Part("A", 0, 30, Textures("7c000a")));

	private static CharacterHistory Pell() => new()
	{
		Name = "Pell",
		Versions =
		[
			Version(0,
				Component("Hair", "8a01", Part("A", 0, 96, Textures("8a010a")), Part("B", 96, 30, Textures("8a010b"))),
				Component("Body", "8b01", Part("A", 0, 60, Textures("8b010a")), Part("B", 60, 60, Textures("8b010b"))),
				Component("Face", "8c01", Part("A", 0, 90, Textures("8c010a")), Part("B", 90, 30, Textures("8c010b")))),
			Version(1,
				Component("Hair", "8a00", Part("A", 0, 60, Textures("8a000a")), Part("B", 60, 30, Textures("8a000b")), Part("C", 90, 30, Textures("8a000c"))),
				Component("Body", "8b00", Part("A", 0, 120, Textures("8b000a"))),
				Component("Face", "8c00", Part("A", 0, 60, Textures("8c000a")), Part("B", 60, 30, Textures("8c000b")), Part("C", 90, 30, Textures("8c000c")))),
		],
		Transitions =
		[
			Transition(0,
				new ComponentTransition { From = "Hair", Targets = [Target("Hair", [Flow("A", "A", 40), Flow("A", "C", 20), Flow("A", "B", 1), Flow("B", "B", 20)])] },
				new ComponentTransition { From = "Body", Targets = [Target("Body", [Flow("A", "A", 40), Flow("B", "A", 40)])] },
				new ComponentTransition { From = "Face", Targets = [Target("Face", [Flow("A", "A", 40), Flow("A", "C", 20), Flow("B", "B", 20)])] }),
		],
	};

	private static CharacterHistory Zora() => new()
	{
		Name = "Zora",
		Versions =
		[
			Version(0, Component("Body", "da01", Part("A", 0, 90, Textures("da010a")))),
			Version(1, Component("Body", "da00", Part("A", 0, 60, Textures("da000a"))), Component("Arms", "db00", Part("A", 0, 45, Textures("db000a")))),
		],
		Transitions = [Transition(0, new ComponentTransition { From = "Body", Targets = [Target("Body", [Flow("A", "A", 30)], (0, 0, 1)), Target("Arms", [Flow("A", "A", 30)], (1, 0, 1))] })],
	};

	private static VersionTransition Transition(int from, params ComponentTransition[] components) =>
		new() { From = from, To = from + 1, Components = [.. components] };

	private static ComponentTransition Moved(string component, params (int From, int To)[] bones) =>
		new() { From = component, Targets = [Target(component, [], [.. bones.Select(b => (b.From, b.To, 1.0))])] };

	private static ComponentTarget Target(string component, List<PartFlow> parts, params (int From, int To, double Share)[] bones) =>
		new() { Component = component, Parts = parts, Bones = bones.ToDictionary(b => b.From, b => new BoneLink { To = b.To, Share = b.Share }) };

	private static PartFlow Flow(string from, string to, int vertices) => new() { From = from, To = to, Vertices = vertices };

	private static ComponentSnapshot With(this ComponentSnapshot component, BufferRole role, List<string> layout)
	{
		var layouts = component.Layouts!;
		component.Layouts = new LayoutSet
		{
			Position = role == BufferRole.Position ? layout : layouts.Position,
			Blend = role == BufferRole.Blend ? layout : layouts.Blend,
			Texcoord = role == BufferRole.Texcoord ? layout : layouts.Texcoord,
		};

		return component;
	}
}
