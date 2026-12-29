using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class VertexLayoutTests
{
	private static readonly GeneratedData Data = new(Fill, "--no-geometry");
	private static readonly DumpedVertex[] Skinned = [new(1, 2, 3, [0], [1])];
	private static readonly DumpedVertex[] Rigid = [new(1, 2, 3, [0])];
	private static readonly DumpedComponent Face = new("Face", 1) { Position = "", Blend = "" };

	private static void Fill(DataGenerator data)
	{
		data.Assets.Write(FileOf("Dumped", "HairA-vb0=00010002.txt"), MeshDump.Text(Skinned));
		data.Version("Dumped", "2024-01-10", new DumpedComponent("Hair", 1), new DumpedComponent("Bun", 2));

		var filler = string.Concat(Enumerable.Repeat("filler: ........................\n", 1_000));
		data.Assets.Write(FileOf("Long", "HairA-vb0=00010002.txt"), filler + MeshDump.Text(Skinned));
		data.Version("Long", "2024-01-10", new DumpedComponent("Hair", 1));

		data.Assets.Write(FileOf("Named", "FaceA-vb0=abcdef12.txt"), MeshDump.Text(Skinned));
		data.Version("Named", "2024-01-10", Face);

		data.Assets
			.Write(FileOf("Disagreeing", "FaceA-vb0=abcdef12.txt"), MeshDump.Text(Skinned))
			.Write(FileOf("Disagreeing", "FaceB-vb0=abcdef34.txt"), MeshDump.Text(Rigid));
		data.Version("Disagreeing", "2024-01-10", Face);

		data.Assets.Write(FileOf("Both", "HairA-vb0=00010002.txt"), MeshDump.Text(Skinned));
		UnhashedDump(data, "Both", "Hair");
		data.Version("Both", "2024-01-10", new DumpedComponent("Hair", 1));

		UnhashedDump(data, "Stale", "Hair");
		data.Version("Stale", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Version("Stale", "2024-02-10", new DumpedComponent("Hair", 2));

		UnhashedDump(data, "BelleSunlight", "Body");
		data.Version("BelleSunlight", "2024-01-10", new DumpedComponent("Body", 1));
		data.Version("BelleSunlight", "2024-02-10", new DumpedComponent("Body", 2) { Position = "8a4e97cd" });

		data.Assets.Write(FileOf("Unreadable", "HairA-vb0=00010002.txt"), "not a dump");
		data.Version("Unreadable", "2024-01-10", new DumpedComponent("Hair", 1));
	}

	[Theory]
	[InlineData("Dumped", "Hair")]
	[InlineData("Long", "Hair")]
	[InlineData("Named", "Face")]
	[InlineData("Both", "Hair")]
	public void The_layout_of_each_buffer_is_read_from_the_vertex_dump(string character, string component)
	{
		var layouts = Data.Latest(character, component).Layouts;

		Assert.NotNull(layouts);
		Assert.Equal(["POSITION0:R32G32B32_FLOAT"], layouts.Position);
		Assert.Equal(["BLENDWEIGHTS0:R32G32B32A32_FLOAT", "BLENDINDICES0:R32G32B32A32_UINT"], layouts.Blend);
		Assert.Equal(["TEXCOORD0:R32G32_FLOAT"], layouts.Texcoord);
	}

	[Theory]
	[InlineData("Dumped", "Bun")]
	[InlineData("Disagreeing", "Face")]
	[InlineData("Unreadable", "Hair")]
	public void Without_a_dump_to_trust_there_is_no_layout(string character, string component) => Assert.Null(Data.Latest(character, component).Layouts);

	[Fact]
	public void Dumps_that_cannot_be_used_are_named() =>
		Assert.All(["Disagreeing Face", "UnreadableHairA-vb0=00010002.txt", "StaleHair-vb.buf"], dump => Assert.Contains(dump, Data.Progress));

	[Fact]
	public void A_dump_older_than_the_hashes_describes_only_the_version_it_was_made_for() =>
		Assert.Equal([true, false], Data["Stale"].Versions.Select(HasLayouts));

	[Fact]
	public void A_dump_known_to_be_newer_than_the_hashes_describes_the_newer_version() =>
		Assert.Equal([false, true], Data["BelleSunlight"].Versions.Select(HasLayouts));

	private static bool HasLayouts(CharacterVersion version) => version.Components[0].Layouts is not null;

	private static string FileOf(string character, string dump) => DataGenerator.FileOf(character, character + dump);

	private static void UnhashedDump(DataGenerator data, string character, string component) => data.Assets
		.Write(FileOf(character, component + ".fmt"), MeshDump.Draw(0, 3) + MeshDump.Header(Rigid))
		.Write(FileOf(character, component + "-vb.buf"), MeshDump.Bytes(Rigid));
}
