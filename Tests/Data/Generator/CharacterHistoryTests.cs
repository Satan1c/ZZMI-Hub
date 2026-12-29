using System.Text;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class CharacterHistoryTests
{
	private static readonly GeneratedData Data = new(Fill);

	private static void Fill(DataGenerator data)
	{
		data.Version("Changed", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Assets.Write(DataGenerator.FileOf("Changed", "README.md"), "Assets").Commit("2024-01-20");
		data.Version("Changed", "2024-02-10", new DumpedComponent("Hair", 1) { Traits = "{}" });
		data.Version("Changed", "2024-03-10", new DumpedComponent("Hair", 2), new DumpedComponent("Face", 9));

		data.Assets
			.Write(DataGenerator.FileOf("Dated"), DumpedComponent.HashJson(new DumpedComponent("Hair", 1)))
			.Commit(new DateTimeOffset(2024, 1, 11, 1, 0, 0, TimeSpan.FromHours(3)));

		data.Version("Detailed", "2024-01-10", new DumpedComponent("Hair", 1)
		{
			Starts = [0, 300],
			Counts = [300, 120],
			Classes = ["A", "C"],
			Textures = [new() { ["Diffuse"] = "d0d00001", ["NormalMap"] = "d0d00002" }, new()],
		});

		var capitals = new DumpedComponent("Hair", 0xab) { Textures = [new() { ["Diffuse"] = "D0D0000A" }] };
		data.Version("Capitals", "2024-01-10", capitals with
		{
			Position = capitals.Position.ToUpperInvariant(),
			Blend = capitals.Blend.ToUpperInvariant(),
			Texcoord = capitals.Texcoord.ToUpperInvariant(),
			Draw = capitals.Draw.ToUpperInvariant(),
		});
		data.Version("Capitals", "2024-02-10", capitals with { Textures = [new() { ["Diffuse"] = "d0d0000a" }] });

		data.Version("Partial", "2024-01-10", new DumpedComponent("Hair", 1) { Starts = [0, 300], Textures = [new() { ["Diffuse"] = "d0d00001" }] });

		data.Version("Unclassified", "2024-01-10", new DumpedComponent("Hair", 1) { Starts = [0, 300] });

		data.Assets
			.Write(DataGenerator.FileOf("Marked"), [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(DumpedComponent.HashJson(new DumpedComponent("Hair", 1)))])
			.Commit("2024-01-10");

		data.Version("Broken", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Assets.Write(DataGenerator.FileOf("Broken"), "[{ broken").Commit("2024-01-20");
		data.Version("Broken", "2024-02-10", new DumpedComponent("Hair", 2));

		data.Assets
			.Write(DataGenerator.FileOf("Patchy"), $$"""[null, {"ib": "00090001"}, {"component_name": null}, {{new DumpedComponent("Hair", 1).ToJson()}}]""")
			.Commit("2024-01-10");

		data.Version("Renamed", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Assets.Delete(DataGenerator.FileOf("Renamed"));
		data.Version("RENAMED", "2024-02-10", new DumpedComponent("Hair", 2));

		data.Assets
			.Write("NPCData/Merchant/hash.json", DumpedComponent.HashJson(new DumpedComponent("Body", 3)))
			.Commit("2024-01-10");
	}

	[Fact]
	public void Each_change_of_the_hashes_is_a_version()
	{
		var versions = Data["Changed"].Versions;

		Assert.Equal([(0, "2024-01-10"), (1, "2024-03-10")], versions.Select(version => (version.Index, Day(version))));
		Assert.Equal(["00010001"], versions[0].Components.Select(component => component.Ib));
		Assert.Equal(["00020001", "00090001"], versions[1].Components.Select(component => component.Ib));
	}

	[Fact]
	public void The_day_is_the_one_in_the_time_zone_of_the_commit() => Assert.Equal("2024-01-11", Day(Data["Dated"].Latest()));

	[Fact]
	public void A_component_has_the_hashes_and_parts_of_its_entry()
	{
		var hair = Data.Latest("Detailed");

		Assert.Equal(("00010001", "00010002", "00010003", "00010004", "00010005"), (hair.Ib, hair.Position, hair.Blend, hair.Texcoord, hair.Draw));
		Assert.Equal([("A", 0, 300), ("C", 300, 120)], hair.Parts.Select(part => (part.Class, part.FirstIndex, part.IndexCount ?? 0)));
		Assert.Equal([("Diffuse", ".dds", "d0d00001"), ("NormalMap", ".dds", "d0d00002")], hair.Parts[0].Textures.Select(texture => (texture.Slot, texture.Extension, texture.Hash)));
		Assert.Empty(hair.Parts[1].Textures);
	}

	[Fact]
	public void Hashes_in_capitals_are_the_same_hashes()
	{
		var hair = Assert.Single(Data["Capitals"].Versions).Components.Single();

		Assert.Equal(("00ab0002", "00ab0003", "00ab0004", "00ab0005"), (hair.Position, hair.Blend, hair.Texcoord, hair.Draw));
		Assert.Equal("d0d0000a", hair.Parts[0].Textures.Single().Hash);
	}

	[Fact]
	public void An_entry_may_list_the_textures_of_its_first_parts_only() =>
		Assert.Equal([1, 0], Data.Latest("Partial").Parts.Select(part => part.Textures.Count));

	[Fact]
	public void Parts_of_an_old_entry_without_classes_are_lettered_in_order() =>
		Assert.Equal([("A", false), ("B", false)], Data.Latest("Unclassified").Parts.Select(part => (part.Class, part.Classified)));

	[Fact]
	public void A_hash_json_may_start_with_a_byte_order_mark() => Assert.Equal("00010001", Data.Latest("Marked").Ib);

	[Fact]
	public void A_hash_json_that_cannot_be_read_is_skipped() =>
		Assert.Equal(["2024-01-10", "2024-02-10"], Data["Broken"].Versions.Select(Day));

	[Fact]
	public void An_entry_that_cannot_be_read_is_left_out_alone() =>
		Assert.Equal(["Hair"], Data["Patchy"].Latest().Components.Select(component => component.Name));

	[Fact]
	public void A_folder_renamed_only_in_case_stays_one_character() => Assert.Equal(2, Data["RENAMED"].Versions.Count);

	[Fact]
	public void Only_playable_characters_are_read_unless_other_categories_are_asked_for()
	{
		using var data = new DataGenerator();
		Fill(data);

		data.Run("--categories", "NPCData,PlayerCharacterData");

		Assert.DoesNotContain(Data.Database.Characters, character => character.Name == "Merchant");
		Assert.Contains(data.Load().Characters, character => character.Name == "Merchant");
		Assert.Contains(data.Load().Characters, character => character.Name == "Changed");
	}

	[Fact]
	public void Only_the_characters_asked_for_are_read()
	{
		using var data = new DataGenerator();
		Fill(data);

		data.Run("--characters", "dated,Patchy");

		Assert.Equal(["Dated", "Patchy"], data.Load().Characters.Select(character => character.Name));
	}

	private static string Day(CharacterVersion version) => $"{version.Date:yyyy-MM-dd}";
}
