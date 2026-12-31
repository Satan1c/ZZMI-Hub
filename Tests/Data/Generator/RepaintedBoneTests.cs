using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class RepaintedBoneTests
{
	private const int Enough = 20;
	private const int TooFew = 10;

	private static readonly GeneratedData Data = new(Fill);

	private static void Fill(DataGenerator data)
	{
		Repaint(data, "Clear", Row(Enough, [0, 1], [0.85f, 0.15f]), Row(Enough, [5, 6], [0.8f, 0.2f]));
		Repaint(data, "Small", Row(TooFew, [0, 1], [0.85f, 0.15f]), Row(TooFew, [5, 6], [0.8f, 0.2f]));
		Repaint(data, "Ambiguous", Row(Enough, [0], [0.9f]), Row(Enough, [5, 6], [0.5f, 0.4f]));
		Repaint(data, "Faded", Row(Enough, [0], [0.9f]), Row(Enough, [5], [0.3f]));

		var (sameBefore, sameAfter) = (new DumpedVertex(0, 1, 1, [0], [0.5f]), new DumpedVertex(0, 1, 1, [7], [0.5f]));
		Repaint(data, "Voted", [.. Row(Enough, [0], [0.9f]), sameBefore], [.. Row(Enough, [5], [0.8f]), sameAfter]);

		Split(
			data,
			"Shared",
			[.. Row(Enough, [0], [0.9f]), .. Row(TooFew, [0], [0.9f], height: 1)],
			hair: Row(Enough, [5], [0.8f]),
			sleeves: Row(TooFew, [3], [0.8f], height: 1));
		Split(
			data,
			"VotedElsewhere",
			[.. Row(TooFew, [0], [0.9f]), .. Row(Enough, [0], [0.9f], height: 1)],
			hair: Row(TooFew, [5], [0.9f]),
			sleeves: Row(Enough, [3], [0.8f], height: 1));
	}

	[Fact]
	public void A_repainted_bone_is_found_by_its_overlap() => Assert.Equal([(0, 5, 1.0), (1, 6, 1.0)], Bones("Clear"));

	[Theory]
	[InlineData("Small")]
	[InlineData("Ambiguous")]
	[InlineData("Faded")]
	public void A_repainted_bone_without_clear_evidence_gets_no_link(string character) => Assert.Empty(Bones(character));

	[Fact]
	public void One_equal_weight_counts_more_than_any_overlap() => Assert.Equal([(0, 7, 1.0)], Bones("Voted"));

	[Fact]
	public void A_repainted_bone_of_a_split_component_gets_only_its_share()
	{
		Assert.Equal([(0, 5, 0.6667)], Bones("Shared", "Hair"));
		Assert.Empty(Bones("Shared", "Sleeves"));
	}

	[Fact]
	public void Equal_weights_in_one_target_rule_out_an_overlap_in_another()
	{
		Assert.Equal([(0, 5, 1.0)], Bones("VotedElsewhere", "Hair"));
		Assert.Empty(Bones("VotedElsewhere", "Sleeves"));
	}

	private static IEnumerable<(int From, int To, double Share)> Bones(string character) =>
		Bones(Assert.Single(Step(character).Targets));

	private static IEnumerable<(int From, int To, double Share)> Bones(string character, string component) =>
		Bones(Assert.Single(Step(character).Targets, target => target.Component == component));

	private static IEnumerable<(int From, int To, double Share)> Bones(ComponentTarget target) =>
		target.Bones.Select(bone => (bone.Key, bone.Value.To, bone.Value.Share));

	private static ComponentTransition Step(string character) => Assert.Single(Assert.Single(Data[character].Transitions).Components);

	private static void Repaint(DataGenerator data, string character, DumpedVertex[] before, DumpedVertex[] after)
	{
		Original(data, character, before);

		data.Assets.Write(FileOf(character, "HairA-vb0=00020002.txt"), MeshDump.Text(after));
		data.Version(character, "2024-02-10", new DumpedComponent("Hair", 2));
	}

	private static void Split(DataGenerator data, string character, DumpedVertex[] before, DumpedVertex[] hair, DumpedVertex[] sleeves)
	{
		Original(data, character, before);

		data.Assets
			.Write(FileOf(character, "HairA-vb0=00020002.txt"), MeshDump.Text(hair))
			.Write(FileOf(character, "SleevesA-vb0=00030002.txt"), MeshDump.Text(sleeves));
		data.Version(character, "2024-02-10", new DumpedComponent("Hair", 2), new DumpedComponent("Sleeves", 3));
	}

	private static void Original(DataGenerator data, string character, DumpedVertex[] vertices)
	{
		data.Assets.Write(FileOf(character, "HairA-vb0=00010002.txt"), MeshDump.Text(vertices));
		data.Version(character, "2024-01-10", new DumpedComponent("Hair", 1));
	}

	private static string FileOf(string character, string dump) => DataGenerator.FileOf(character, character + dump);

	private static DumpedVertex[] Row(int count, int[] bones, float[] weights, float height = 0) =>
		[.. Enumerable.Range(0, count).Select(i => new DumpedVertex(i, height, 1, bones, weights))];
}
