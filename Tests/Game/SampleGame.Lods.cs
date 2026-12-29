using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tests.Game;

internal static partial class SampleGame
{
	private const string SharedLodFace = "9b10";

	private static CharacterHistory Tova() => new()
	{
		Name = "Tova",
		Versions =
		[
			Version(0, [.. TovaMeshes(), Component("Hair", "9d01", Part("A", 0, 120, Textures("9d000a")), Part("B", 120, 60, Textures("9d000b")))]),
			Version(1, [.. TovaMeshes(), Component("Hair", "9d00", Part("A", 0, 150, Textures("9d000a")), Part("B", 150, 60, Textures("9d000b")))]),
		],
		Lods = [FirstLevel(), SecondLevel()],
	};

	private static ComponentSnapshot[] TovaMeshes() =>
	[
		Component("Body", "9a00", Part("A", 0, 90, Textures("9a000a")), Part("B", 90, 30, Textures("9a000b"))),
		Component("Face", "9b00", Part("A", 0, 60, Textures("9b000a", 3, 5)), Part("B", 60, 45, Textures("9b000b", 3, 5))),
		Component("Arms", "9e00", Part("A", 0, 30, Textures("9e000a"))),
		Component("Legs", "9f00", Part("A", 0, 45, Textures("9f000a"))),
		Component("Tail", "9800", Part("A", 0, 45, Textures("98000a"))),
		TovaCape("9c00", 36),
	];

	private static LodLevel FirstLevel()
	{
		var body = Component("Body", "9a10", Part("A", 0, 45, Textures("9a100a")), Part("B", 45, 15, Textures("9a100b")));
		body.BoneRemap = Lacking(3, (2, 0.75), (1, 0.25));

		var face = Component("Face", SharedLodFace, Part("A", 0, 30, Textures("9b100a", 3, 5)), Part("B", 30, 18, Textures("9b100b", 3, 5)));

		var legs = Component("Legs", "9f10", Part("A", 0, 24, Textures("9f000a")));
		legs.Offset = new LodOffset { Y = 0.5f };

		var cape = TovaCape("9c10", 18);
		cape.BoneRemap = Lacking(3, (2, 0.75), (1, 0.25));

		var tail = Component("Tail", "9810", Part("A", 0, 15, Textures("98000a")));
		tail.Layouts = null;

		return new LodLevel { Level = 1, Components = [body, face, TovaHair(), Component("Arms", "9e00", Part("A", 0, 30, Textures("9e000a"))), legs, tail, cape] };
	}

	private static LodLevel SecondLevel()
	{
		var body = Component("Body", "9a20", Part("A", 0, 24, Textures("9a200a")), Part("B", 24, 12, Textures("9a200b")));
		body.Rotation = new LodRotation { X = 90 };

		var face = Component("Face", "9b20", Part("B", 0, 6, Textures("9b200b", 3, 5)), Part("A", 6, 15, Textures("9b200a", 3, 5)));

		var arms = Component("Arms", "9e20", Part("A", 0, 15, Textures("9e000a"))).With(BufferRole.Texcoord, [Color, Uv, SecondUv]);

		var cape = TovaCape("9c20", 9);
		cape.BoneRemap = Lacking(3, (0, 1));

		return new LodLevel { Level = 2, Components = [body, face, TovaHair(), arms, cape] };
	}

	private static ComponentSnapshot TovaCape(string prefix, int count) =>
		Component("Cape", prefix, Part("A", 0, count, Textures("9c000a"))).With(BufferRole.Blend, PackedBlend);

	private static Dictionary<int, IReadOnlyList<BoneLink>> Lacking(int bone, params (int To, double Share)[] instead) =>
		new() { [bone] = [.. instead.Select(b => new BoneLink { To = b.To, Share = b.Share })] };

	private static ComponentSnapshot TovaHair() => Component("Hair", "9d10", Part("A", 0, 75, Textures("9d100a")));
}
