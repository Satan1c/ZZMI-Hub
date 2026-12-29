using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Scale;

[CollectionDefinition(DisableParallelization = true)]
[Collection(typeof(ScaleTests))]
public sealed class ScaleTests
{
	private const int Growth = 4;
	private const int Quadratic = Growth * Growth;

	[Fact]
	public void A_mod_of_many_files_in_one_namespace_is_formatted_in_reasonable_time()
	{
		AssertGrowsLessThan(Quadratic * 3 / 2, 600, WriteNamespace, mod =>
			Assert.All(Directory.GetFiles(mod, "Lod*.ini"), file => Assert.Contains("override_byte_stride = 40", File.ReadAllText(file))));
	}

	[Fact]
	public void A_long_run_of_blocks_with_the_same_condition_is_merged_in_reasonable_time()
	{
		AssertGrowsLessThan(Quadratic / 2, 20_000, WriteBlocks, mod =>
			Assert.Single(File.ReadLines(Path.Combine(mod, "mod.ini")), line => line.StartsWith("if ", StringComparison.Ordinal)));
	}

	[Fact]
	public void A_library_of_many_mods_is_repaired_in_reasonable_time()
	{
		AssertGrowsLessThan(Growth * 3 / 2, 400, WriteLibrary, tools: "format,slotfix", check: library =>
			Assert.All(Directory.GetFiles(library, "mod.ini", SearchOption.AllDirectories), file => Assert.Contains("SetTextures", File.ReadAllText(file))));
	}

	private static void AssertGrowsLessThan(int limit, int size, Action<string, int> write, Action<string> check, string tools = "format")
	{
		BytesToRun(tools, size / Growth, write, check);

		var small = BytesToRun(tools, size / Growth, write, check);
		var large = BytesToRun(tools, size, write, check);

		Assert.True(large < small * limit, $"{small} bytes grew to {large} for a mod {Growth} times as big.");
	}

	private static long BytesToRun(string tools, int size, Action<string, int> write, Action<string> check)
	{
		using var install = new TempFolder();
		SampleInstall.Write(install.Path);
		var mod = Directory.CreateDirectory(Path.Combine(install.Path, "Mods", "Scale")).FullName;
		write(mod, size);

		var before = GC.GetTotalAllocatedBytes(precise: true);
		var outcome = HubProgram.Run("run", tools, mod, "--data", SampleInstall.DataOf(install.Path, SampleData.Characters));
		var allocated = GC.GetTotalAllocatedBytes(precise: true) - before;

		Assert.True(outcome.ExitCode == 0, outcome.Output);
		check(mod);

		return allocated;
	}

	private static void WriteNamespace(string mod, int files)
	{
		File.WriteAllText(Path.Combine(mod, "Resources.ini"), """
			namespace = Hero

			[ResourceBodyPosition]
			type = Buffer
			stride = 40

			[TextureOverrideBase]
			hash = 11111111
			vb0 = ResourceBodyPosition

			""");

		for (var i = 0; i < files; i++)
			File.WriteAllText(Path.Combine(mod, $"Lod{i}.ini"), $"""
				namespace = Hero

				[TextureOverrideRaiseLoD{i}]
				hash = {i + 1:x8}
				override_byte_stride = 100

				""");
	}

	private static void WriteLibrary(string library, int mods)
	{
		for (var i = 0; i < mods; i++)
			File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(library, $"Mod{i}")).FullName, "mod.ini"), """
				[TextureOverrideBodyA]
				hash = 1a000000
				match_first_index = 0
				match_index_count = 300
				handling = skip
				ps-t3 = ref ResourceBodyALightMap
				drawindexed = auto

				[ResourceBodyALightMap]

				""");
	}

	private static void WriteBlocks(string mod, int blocks) =>
		File.WriteAllText(Path.Combine(mod, "mod.ini"), """
			[Constants]
			global persist $a = 0

			[TextureOverrideBase]
			hash = 11111111
			ps-t20 = null

			""" + string.Concat(Enumerable.Repeat("if $a > 0\n\tps-t21 = null\nendif\n", blocks)));
}
