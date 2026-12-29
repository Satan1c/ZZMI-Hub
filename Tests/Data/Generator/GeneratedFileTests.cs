using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Data.Generator;

[Trait("Area", "Data")]
public sealed class GeneratedFileTests
{
	[Fact]
	public void Hashes_of_more_than_one_character_are_listed_as_shared()
	{
		var data = new GeneratedData(generator =>
		{
			generator.Version("Rhea", "2024-01-10", Hair(1, "d0d00001"));
			generator.Version("Rhea", "2024-02-10", Hair(1, "d0d00002"));
			generator.Version("Orion", "2024-01-10", Hair(2, "d0d00001") with { Blend = "00010001" });
		});

		Assert.Equal(["00010001", "d0d00001"], data.Database.SharedHashes);
	}

	[Fact]
	public void The_same_repository_always_gives_the_same_file()
	{
		using var data = new DataGenerator();
		data.Version("Rhea", "2024-01-10", Hair(1, "d0d00001"), new DumpedComponent("Face", 3));
		data.Version("Orion", "2024-02-10", Hair(2, "d0d00002"));

		data.Run();
		var first = File.ReadAllBytes(data.Output);
		data.Run();

		Assert.Equal(first, File.ReadAllBytes(data.Output));
		Assert.Equal(new DateTimeOffset(2024, 2, 10, 0, 0, 0, TimeSpan.Zero), data.Load().Generated);
	}

	private static DumpedComponent Hair(int seed, string texture) => new("Hair", seed) { Textures = [new() { ["Diffuse"] = texture }] };
}
