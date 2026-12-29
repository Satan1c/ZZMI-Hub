using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class LodLevelTests
{
	private static readonly DumpedComponent Hair = new("Hair", 1);
	private static readonly GeneratedData Data = new(Fill, "--no-geometry", "--categories", "PlayerCharacterData,NPCData");

	private static void Fill(DataGenerator data)
	{
		data.Version("Levels", "2024-01-10", Hair);
		Level(data, "LevelsLoD2", new DumpedComponent("Hair", 0x102));
		Level(data, "LevelsLoD0", Hair);
		Level(data, "LevelsLoD1", new DumpedComponent("Hair", 0x101));
		data.Lods.Write("LevelsLoD1/LevelsHairA-vb0=01010002.txt", MeshDump.Text([new(1, 2, 3, [0], [1])]));

		data.Version("Joined", "2024-01-10", Hair);
		Level(data, "JoinedLoD0", Hair);
		Level(data, "JoinedLoD012", new DumpedComponent("Hair", 0x101));

		data.Version("Parts", "2024-01-10", Hair, new DumpedComponent("Face", 2) { Position = "" }, new DumpedComponent("Cape", 4));
		Level(data, "PartsLoD0", Hair, new DumpedComponent("Face", 2), new DumpedComponent("Cape", 3), new DumpedComponent("Extra", 5));
		Level(data, "PartsLoD1", new("Hair", 0x101), new("Face", 0x102), new("Cape", 0x103), new("Extra", 0x105));

		data.Version("Nested", "2024-01-10", Hair);
		Level(data, "NESTED/NestedLoD0", Hair);
		Level(data, "NESTED/NestedLoD1", new DumpedComponent("Hair", 0x101));
		Level(data, "NestedLoD1", new DumpedComponent("Hair", 0x102));

		data.Version("Unreadable", "2024-01-10", Hair);
		data.Lods.Write("UnreadableLoD0/hash.json", "{ broken");
		Level(data, "UnreadableLoD1", new DumpedComponent("Hair", 0x101));

		data.Version("Common", "2024-01-10", Hair);
		data.Assets.Write("NPCData/Common/hash.json", DumpedComponent.HashJson(Hair)).Commit("2024-03-10");
		Level(data, "CommonLoD0", Hair);
		Level(data, "CommonLoD1", new DumpedComponent("Hair", 0x101));

		data.Version("Reordered", "2024-01-10", Textured(1, "d0d00001", "d0d00002", "d0d00003"));
		Level(data, "ReorderedLoD0", Textured(1, "d0d00001", "d0d00002", "d0d00003"));
		Level(data, "ReorderedLoD1", Textured(0x101, "d0d00001", "d0d00003", "d0d00002"));

		data.Version("Unsettled", "2024-01-10", Textured(1, "d0d00001", "d0d00001", "d0d00003"));
		Level(data, "UnsettledLoD0", Textured(1, "d0d00001", "d0d00001", "d0d00003"));
		Level(data, "UnsettledLoD1", Textured(0x101, "d0d00003", "d0d00001", "d0d00001"));

		Level(data, "StrangerLoD0", Hair);
		Level(data, "StrangerLoD1", new DumpedComponent("Hair", 0x101));

		data.Lods.Commit("2024-04-10");
	}

	[Fact]
	public void Levels_are_listed_from_the_nearest_on()
	{
		var levels = Data["Levels"].Lods;

		Assert.Equal([1, 2], levels.Select(level => level.Level));
		Assert.Equal(["01010001", "01020001"], levels.Select(level => level.Components.Single().Ib));
	}

	[Fact]
	public void A_level_has_the_layouts_of_its_own_dumps()
	{
		var levels = Data["Levels"].Lods;

		Assert.Equal(["POSITION0:R32G32B32_FLOAT"], levels[0].Components[0].Layouts?.Position);
		Assert.Null(levels[1].Components[0].Layouts);
	}

	[Fact]
	public void A_folder_with_one_model_for_all_levels_adds_none() => Assert.Empty(Data["Joined"].Lods);

	[Fact]
	public void Components_the_character_no_longer_has_are_left_out_and_named()
	{
		Assert.Equal(["Hair", "Face"], Data["Parts"].Lods.Single().Components.Select(component => component.Name));
		Assert.Contains("Parts LoD0 Cape", Data.Progress);
	}

	[Fact]
	public void A_folder_for_the_character_wins_over_an_older_copy_beside_it() =>
		Assert.Equal("01010001", Data["Nested"].Lods.Single().Components.Single().Ib);

	[Fact]
	public void Without_a_readable_full_model_there_are_no_levels() => Assert.Empty(Data["Unreadable"].Lods);

	[Fact]
	public void A_name_in_two_categories_gets_the_levels_where_it_was_updated_last()
	{
		var characters = Data.Database.Characters.Where(character => character.Name == "Common");

		Assert.Equal(["2024-01-10: 0", "2024-03-10: 1"], characters.Select(character => $"{character.Latest().Date:yyyy-MM-dd}: {character.Lods.Count}").Order());
	}

	[Fact]
	public void Parts_in_another_order_are_named_after_their_textures() => Assert.Equal(["A", "C", "B"], PartsOf("Reordered"));

	[Fact]
	public void Parts_that_could_be_either_are_left_out_and_named()
	{
		Assert.Equal(["C"], PartsOf("Unsettled"));
		Assert.Contains("B unresolved", Data.Progress);
	}

	[Fact]
	public void Levels_of_a_character_without_history_are_named() => Assert.Contains("Stranger", Data.Progress);

	[Fact]
	public void The_data_names_both_repositories_and_the_date_of_the_newer_one()
	{
		Assert.Matches("^local:.+@[0-9a-f]+; lods local:.+@[0-9a-f]+$", Data.Database.Source);
		Assert.Equal(new DateTimeOffset(2024, 4, 10, 0, 0, 0, TimeSpan.Zero), Data.Database.Generated);
	}

	private static IEnumerable<string> PartsOf(string character) => Data[character].Lods.Single().Components.Single().Parts.Select(part => part.Class);

	private static void Level(DataGenerator data, string folder, params DumpedComponent[] components) =>
		data.Lods.Write($"{folder}/hash.json", DumpedComponent.HashJson(components));

	private static DumpedComponent Textured(int seed, params string[] textures) => new("Hair", seed)
	{
		Starts = [.. textures.Index().Select(texture => texture.Index * 30)],
		Textures = [.. textures.Select(texture => new Dictionary<string, string> { ["Diffuse"] = texture })],
	};
}
