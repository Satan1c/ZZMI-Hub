using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class IndexCountTests
{
	private static readonly GeneratedData Data = new(Fill, "--no-geometry");

	private static void Fill(DataGenerator data)
	{
		var hair = new DumpedComponent("Hair", 1) { Starts = [0, 30, 60] };

		data.Assets.Write(FileOf("Listed", "HairA-ib=00010001.txt"), MeshDump.Indices(0, new int[27]));
		data.Version("Listed", "2024-01-10", hair with { Counts = [30, 30, 12] });

		data.Assets
			.Write(FileOf("Dumped", "HairA-ib=00010001.txt"), MeshDump.Indices(0, new int[27]))
			.Write(FileOf("Dumped", "HairB-ib=00010001.txt"), MeshDump.Indices(33, new int[24]))
			.Write(FileOf("Dumped", "HairC-ib=00010001.txt"), MeshDump.Indices(60, new int[12]));
		data.Version("Dumped", "2024-01-10", hair);

		DumpedVertex[] mesh = [new(1, 2, 3, [0])];
		data.Assets
			.Write(FileOf("Drawn", "Hair.fmt"), MeshDump.Draw(0, 21) + MeshDump.Draw(60, 15) + MeshDump.Header(mesh))
			.Write(FileOf("Drawn", "Hair-vb.buf"), MeshDump.Bytes(mesh));
		data.Version("Drawn", "2024-01-10", hair);

		data.Assets
			.Write(FileOf("Whole", "Hair-ib=00010001.fmt"), "format: DXGI_FORMAT_R16_UINT\n")
			.Write(FileOf("Whole", "Hair-ib=00010001.buf"), MeshDump.IndexBytes(new int[90]));
		data.Version("Whole", "2024-01-10", hair);

		data.Version("Uneven", "2024-01-10", hair with { Starts = [0, 31, 61] });

		data.Version("Unmeasured", "2024-01-10", hair with { Counts = [30, 0, 0] });

		data.Version("Overlapping", "2024-01-10", hair with { Counts = [45, 30, 12] });
	}

	[Theory]
	[InlineData("Listed", 30, 30, 12)]
	[InlineData("Dumped", 27, 30, 12)]
	[InlineData("Drawn", 21, 30, 15)]
	[InlineData("Whole", 30, 30, 30)]
	[InlineData("Uneven", 0, 30, 0)]
	[InlineData("Unmeasured", 30, 30, 0)]
	[InlineData("Overlapping", 45, 30, 12)]
	public void Counts_come_from_the_best_source_there_is(string character, params int[] counts) =>
		Assert.Equal(counts, Data.Latest(character).Parts.Select(part => part.IndexCount ?? 0));

	[Fact]
	public void Parts_that_overlap_are_named() => Assert.Contains("Hair part A", Data.Progress);

	private static string FileOf(string character, string dump) => DataGenerator.FileOf(character, character + dump);
}
