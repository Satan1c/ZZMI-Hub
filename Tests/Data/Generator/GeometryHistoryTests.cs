using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class GeometryHistoryTests
{
	private static readonly GeneratedData Data = new(Fill);
	private static readonly DumpedVertex[] Bangs = Row(height: 0, bone: 0);
	private static readonly DumpedVertex[] Cuffs = Row(height: 1, bone: 1);

	private static void Fill(DataGenerator data)
	{
		data.Assets
			.Write(FileOf("Split", "HairA-vb0=00010002.txt"), MeshDump.Text([.. Bangs, .. Cuffs]))
			.Write(FileOf("Split", "HairA-ib=00010001.txt"), MeshDump.Indices(0, Triangles(0)))
			.Write(FileOf("Split", "HairB-ib=00010001.txt"), MeshDump.Indices(24, Triangles(10)));
		data.Version("Split", "2024-01-10", new DumpedComponent("Hair", 1) { Starts = [0, 24] });
		data.Assets
			.Write(FileOf("Split", "HairA-vb0=00020002.txt"), MeshDump.Text(Row(height: 0, bone: 5)))
			.Write(FileOf("Split", "HairA-ib=00020001.txt"), MeshDump.Indices(0, Triangles(0)))
			.Write(FileOf("Split", "SleevesA-vb0=00030002.txt"), MeshDump.Text(Cuffs))
			.Write(FileOf("Split", "SleevesA-ib=00030001.txt"), MeshDump.Indices(0, Triangles(0)));
		data.Version("Split", "2024-02-10", new DumpedComponent("Hair", 2), new DumpedComponent("Sleeves", 3));

		data.Assets.Write(FileOf("Touching", "HairA-vb0=00010002.txt"), MeshDump.Text([.. Bangs, .. Cuffs[..3]]));
		data.Version("Touching", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Assets
			.Write(FileOf("Touching", "HairA-vb0=00020002.txt"), MeshDump.Text(Bangs))
			.Write(FileOf("Touching", "SleevesA-vb0=00030002.txt"), MeshDump.Text(Cuffs));
		data.Version("Touching", "2024-02-10", new DumpedComponent("Hair", 2), new DumpedComponent("Sleeves", 3));

		data.Assets.Write(FileOf("Remade", "HairA-vb0=00010002.txt"), MeshDump.Text(Bangs));
		data.Version("Remade", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Assets.Write(FileOf("Remade", "HairA-vb0=00020002.txt"), MeshDump.Text(Row(height: 7, bone: 0)));
		data.Version("Remade", "2024-02-10", new DumpedComponent("Hair", 2));

		data.Assets.Write(FileOf("Rigid", "HairA-vb0=00010002.txt"), MeshDump.Text(Bangs));
		data.Version("Rigid", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Assets.Write(FileOf("Rigid", "HairA-vb0=00020002.txt"), MeshDump.Text([.. Row(height: 0, bone: 3).Select(vertex => vertex with { Weights = null })]));
		data.Version("Rigid", "2024-02-10", new DumpedComponent("Hair", 2));

		RawDump(data, "Raw", "HairA-vb0=00010002", Bangs);
		data.Version("Raw", "2024-01-10", new DumpedComponent("Hair", 1));
		RawDump(data, "Raw", "HairA-vb0=00020002", Row(height: 0, bone: 5));
		data.Version("Raw", "2024-02-10", new DumpedComponent("Hair", 2));

		UnhashedDump(data, "Unhashed", Bangs);
		data.Version("Unhashed", "2024-01-10", new DumpedComponent("Hair", 1));
		UnhashedDump(data, "Unhashed", Row(height: 0, bone: 5));
		data.Version("Unhashed", "2024-02-10", new DumpedComponent("Hair", 2));

		data.Assets.Write(FileOf("Returned", "HairA-vb0=00010002.txt"), MeshDump.Text(Bangs));
		data.Version("Returned", "2024-01-10", new DumpedComponent("Hair", 1));
		data.Assets
			.Write(FileOf("Returned", "BunA-vb0=00020002.txt"), MeshDump.Text(Bangs))
			.Delete(FileOf("Returned", "HairA-vb0=00010002.txt"));
		data.Version("Returned", "2024-02-10", new DumpedComponent("Bun", 2));
		data.Version("Returned", "2024-03-10", new DumpedComponent("Hair", 1));

		data.Assets
			.Write(FileOf("Damaged", "HairA-vb0=00010002.fmt"), MeshDump.Header(Bangs))
			.Write(FileOf("Damaged", "HairA-vb0=00010002.buf"), [1, 2, 3]);
		data.Version("Damaged", "2024-01-10", new DumpedComponent("Hair", 1));
		RawDump(data, "Damaged", "HairA-vb0=00020002", Bangs);
		data.Version("Damaged", "2024-02-10", new DumpedComponent("Hair", 2));
	}

	[Fact]
	public void A_component_that_was_split_is_followed_into_each_new_one()
	{
		var hair = Step("Split");

		Assert.Equal(["Hair", "Sleeves"], hair.Targets.Select(target => target.Component));
		Assert.Equal([(0, 5, 1.0)], Bones(hair.Targets[0]));
		Assert.Equal([(1, 1, 1.0)], Bones(hair.Targets[1]));
		Assert.Equal([("A", "A", 10)], hair.Targets[0].Parts.Select(flow => (flow.From, flow.To, flow.Vertices)));
		Assert.Equal([("B", "A", 10)], hair.Targets[1].Parts.Select(flow => (flow.From, flow.To, flow.Vertices)));
	}

	[Fact]
	public void A_few_vertices_shared_at_a_seam_make_no_split() =>
		Assert.Equal(["Hair"], Step("Touching").Targets.Select(target => target.Component));

	[Fact]
	public void A_mesh_made_anew_has_no_link_to_the_old_one() => Assert.Empty(Data["Remade"].Transitions);

	[Theory]
	[InlineData("Rigid", 3)]
	[InlineData("Raw", 5)]
	[InlineData("Unhashed", 5)]
	public void Every_kind_of_dump_tells_the_new_bones(string character, int bone) =>
		Assert.Equal([(0, bone, 1.0)], Bones(Assert.Single(Step(character).Targets)));

	[Fact]
	public void The_dump_of_a_version_that_returns_is_read_from_when_it_was_there()
	{
		var last = Assert.Single(Data["Returned"].Transitions, transition => transition.To == 2);

		Assert.Equal(["Hair"], Assert.Single(last.Components).Targets.Select(target => target.Component));
	}

	[Fact]
	public void A_damaged_dump_is_named_and_only_its_geometry_is_missing()
	{
		Assert.Equal(2, Data["Damaged"].Versions.Count);
		Assert.Empty(Data["Damaged"].Transitions);
		Assert.Contains("DamagedHairA-vb0=00010002.buf", Data.Progress);
	}

	[Fact]
	public void Without_geometry_only_the_layouts_are_read_from_the_dumps()
	{
		var data = new GeneratedData(Fill, "--no-geometry", "--characters", "Split");

		Assert.Empty(data["Split"].Transitions);
		Assert.Equal(["TEXCOORD0:R32G32_FLOAT"], data.Latest("Split").Layouts?.Texcoord);
	}

	private static ComponentTransition Step(string character) => Assert.Single(Assert.Single(Data[character].Transitions).Components);

	private static IEnumerable<(int From, int To, double Share)> Bones(ComponentTarget target) =>
		target.Bones.Select(bone => (bone.Key, bone.Value.To, bone.Value.Share));

	private static string FileOf(string character, string dump) => DataGenerator.FileOf(character, character + dump);

	private static DumpedVertex[] Row(float height, int bone) => [.. Enumerable.Range(0, 10).Select(i => new DumpedVertex(i, height, 1, [bone], [1]))];

	private static int[] Triangles(int first) => [.. Enumerable.Range(0, 8).SelectMany(i => new[] { first + i, first + i + 1, first + i + 2 })];

	private static void RawDump(DataGenerator data, string character, string name, DumpedVertex[] vertices) => data.Assets
		.Write(FileOf(character, name + ".fmt"), MeshDump.Header(vertices))
		.Write(FileOf(character, name + ".buf"), MeshDump.Bytes(vertices));

	private static void UnhashedDump(DataGenerator data, string character, DumpedVertex[] vertices) => data.Assets
		.Write(FileOf(character, "Hair.fmt"), MeshDump.Draw(0, 24) + MeshDump.Header(vertices))
		.Write(FileOf(character, "Hair-vb.buf"), MeshDump.Bytes(vertices))
		.Write(FileOf(character, "HairA-ib.buf"), MeshDump.IndexBytes(Triangles(0)));
}
