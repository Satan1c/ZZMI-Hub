using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class LodMeshTests
{
	private static readonly DumpedVertex[] Body = LopsidedBody();
	private static readonly DumpedVertex[] TurnedBody = [.. Body.Select(Turned)];
	private static readonly DumpedVertex[] SimpleBody = [.. TurnedBody.Where((_, i) => i % 10 == 0)];
	private static readonly GeneratedData Data = new(Fill);

	private static void Fill(DataGenerator data)
	{
		Character(data, "Turned", Body, TurnedBody, SimpleBody);
		Character(data, "Still", Body, [.. Body.Where((_, i) => i % 3 == 0)]);
		Character(data, "Moved", Body, [.. TurnedBody.Select(vertex => vertex with { Z = vertex.Z + 3 })]);
		Character(data, "Nudged", Body, [.. TurnedBody.Select(vertex => vertex with { Z = vertex.Z + 0.05f })]);
		Character(data, "Tiny", [.. Body.Take(39)], [.. TurnedBody.Take(39)]);

		Character(
			data,
			"Fewer bones",
			[.. Body.Select(vertex => vertex with { Bones = [vertex.Y > 1 ? 5 : vertex.Y > 0 ? 2 : 1] })],
			[.. Body.Select(vertex => vertex with { Bones = [vertex.Y > 0 ? 2 : 1] })]);

		DumpedComponent parts = new("Body", 1) { Starts = [0, 30, 60], Counts = [30, 30, 30], Textures = [.. Enumerable.Repeat(new Dictionary<string, string> { ["Diffuse"] = "d0d00001" }, 3)] };
		data.Version("Reordered", "2024-01-10", parts);
		Level(data, "Reordered", 0, parts, [.. Clump(0), .. Clump(10), .. Clump(20)]);
		Level(data, "Reordered", 1, parts with { Seed = 2 }, [.. Clump(0), .. Clump(20), .. Clump(10)]);

		data.Assets
			.Write(DataGenerator.FileOf("Replaced", "ReplacedBodyA-vb0=00010002.txt"), MeshDump.Text(Body))
			.Write(DataGenerator.FileOf("Replaced", "ReplacedBodyA-ib=00010001.txt"), Indices(0, Body.Length));
		data.Version("Replaced", "2024-01-10", Whole(1, Body));
		Level(data, "Replaced", 0, Whole(9, Body), TurnedBody);
		Level(data, "Replaced", 1, Whole(2, TurnedBody), TurnedBody);

		data.Lods.Commit("2024-01-10");
	}

	[Theory]
	[InlineData("Turned")]
	[InlineData("Nudged")]
	[InlineData("Replaced")]
	public void A_turned_mesh_gets_its_rotation(string character)
	{
		var body = LevelOf(character);

		Assert.Equal(new LodRotation { X = -90 }, body.Rotation);
		Assert.Null(body.Offset);
	}

	[Theory]
	[InlineData("Still")]
	[InlineData("Tiny")]
	public void A_mesh_that_is_not_clearly_turned_gets_no_rotation(string character) => Assert.Null(LevelOf(character).Rotation);

	[Fact]
	public void A_mesh_too_simple_to_judge_turns_like_the_clear_ones() =>
		Assert.Equal(new LodRotation { X = -90 }, LevelOf("Turned", 2).Rotation);

	[Fact]
	public void A_mesh_that_lies_elsewhere_gets_its_offset()
	{
		var body = LevelOf("Moved");

		Assert.Equal(new LodRotation { X = -90 }, body.Rotation);
		Assert.Equal(3, body.Offset?.Z ?? 0, 0.02);
	}

	[Fact]
	public void A_bone_the_level_dropped_goes_to_the_bone_that_took_over_its_vertices()
	{
		var (bone, targets) = Assert.Single(LevelOf("Fewer bones").BoneRemap!);

		Assert.Equal((5, 2, 1.0), (bone, Assert.Single(targets).To, targets[0].Share));
	}

	[Fact]
	public void A_level_with_all_bones_needs_no_new_ones() => Assert.Null(LevelOf("Still").BoneRemap);

	[Fact]
	public void Parts_in_another_order_are_named_after_their_place() =>
		Assert.Equal(["A", "C", "B"], LevelOf("Reordered").Parts.Select(part => part.Class));

	private static ComponentSnapshot LevelOf(string character, int level = 1) => Data[character].Lods[level - 1].Components.Single();

	private static void Character(DataGenerator data, string character, params DumpedVertex[][] levels)
	{
		data.Version(character, "2024-01-10", Whole(1, levels[0]));

		foreach (var (level, vertices) in levels.Index())
			Level(data, character, level, Whole(level + 1, vertices), vertices);
	}

	private static void Level(DataGenerator data, string character, int level, DumpedComponent body, DumpedVertex[] vertices)
	{
		var folder = $"{character}LoD{level}/";
		data.Lods
			.Write($"{folder}hash.json", DumpedComponent.HashJson(body))
			.Write($"{folder}{character}BodyA-vb0={body.Position}.txt", MeshDump.Text(vertices));

		foreach (var (part, (start, count)) in body.Starts.Zip(body.Counts!).Index())
			data.Lods.Write($"{folder}{character}Body{(char)('A' + part)}-ib={body.Ib}.txt", Indices(start, count));
	}

	private static DumpedComponent Whole(int seed, DumpedVertex[] vertices) => new("Body", seed) { Counts = [vertices.Length / 3 * 3] };

	private static string Indices(int first, int count) => MeshDump.Indices(first, [.. Enumerable.Range(first, count)]);

	private static DumpedVertex[] LopsidedBody()
	{
		var random = new Random(1);

		return [.. Enumerable.Range(0, 399).Select(_ =>
		{
			var x = random.NextSingle() * 2 - 1;
			var y = random.NextSingle() * 4 - 2;
			var z = random.NextSingle() - 0.5f;

			return new DumpedVertex(x, y + 0.3f * x * x, z + 0.2f * y, [0], [1]);
		})];
	}

	private static DumpedVertex Turned(DumpedVertex vertex) => vertex with { Y = vertex.Z, Z = -vertex.Y };

	private static IEnumerable<DumpedVertex> Clump(float x) => Enumerable.Range(0, 30).Select(i => new DumpedVertex(x + i % 3, i % 5, i % 2, [0], [1]));
}
