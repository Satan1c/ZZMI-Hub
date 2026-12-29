using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class GenerateDataTests : IDisposable
{
	private const string DefaultAssets = "Satan1c/ZZ-Model-Importer-Assets";
	private const string DefaultLods = "xardas228/LoDs";
	private static readonly DumpedComponent Hair = new("Hair", 1);

	private readonly TempFolder _folder = new();

	public GenerateDataTests()
	{
		Directory.CreateDirectory(Clones);
		Directory.CreateDirectory(Temporary);
	}

	private string Hosting => Path.Combine(_folder.Path, "hosting");

	private string Home => Path.Combine(_folder.Path, "home");

	private string Clones => Path.Combine(_folder.Path, "clones");

	private string Temporary => Path.Combine(_folder.Path, "temporary");

	private string Output => Path.Combine(_folder.Path, "data.bin");

	public void Dispose() => _folder.Dispose();

	[Fact]
	public void By_default_the_published_repositories_are_read()
	{
		using var old = Host(DefaultAssets).Write(DataGenerator.FileOf("Old"), DumpedComponent.HashJson(Hair)).Commit("2024-01-10");
		using var current = Host(DefaultAssets, "rewrite").Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(Hair)).Commit("2024-01-10");
		using var lods = Host(DefaultLods)
			.Write("RheaLoD0/hash.json", DumpedComponent.HashJson(Hair))
			.Write("RheaLoD1/hash.json", DumpedComponent.HashJson(new DumpedComponent("Hair", 2)))
			.Commit("2024-01-10");
		old.Import();
		current.Import();
		lods.Import();

		var rhea = Assert.Single(Generate("--cache", Clones).Characters);

		Assert.Equal("Rhea", rhea.Name);
		Assert.Single(rhea.Lods);
		Assert.False(Directory.Exists(Home));
	}

	[Fact]
	public void A_kept_clone_is_brought_up_to_date()
	{
		using var assets = Host("own/assets").Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(Hair)).Commit("2024-01-10");
		assets.Import();
		var first = Generate("--github", "own/assets", "--no-lods", "--cache", Clones);
		assets.Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(new DumpedComponent("Hair", 2))).Commit("2024-02-10").Import();

		var second = Generate("--github", "own/assets", "--no-lods", "--cache", Clones);

		Assert.Equal((1, 2), (first.Characters[0].Versions.Count, second.Characters[0].Versions.Count));
	}

	[Fact]
	public void A_kept_clone_that_cannot_be_updated_gives_no_data()
	{
		using var assets = Host("own/assets").Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(Hair)).Commit("2024-01-10");
		assets.Import();
		Generate("--github", "own/assets", "--no-lods", "--cache", Clones);
		File.Delete(Output);
		Directory.Move(Hosting, Path.Combine(_folder.Path, "unreachable"));

		var run = Run("gen-data", "--github", "own/assets", "--no-lods", "-o", Output, "--cache", Clones);

		Assert.Equal(1, run.ExitCode);
		Assert.False(File.Exists(Output));
	}

	[Fact]
	public void Without_a_folder_to_keep_them_in_the_clones_are_removed()
	{
		using var assets = Host("own/assets").Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(Hair)).Commit("2024-01-10");
		assets.Import();

		Generate("--github", "own/assets", "--no-lods");

		Assert.Empty(Directory.EnumerateDirectories(Temporary, "zzmi-hub*"));
		Assert.False(Directory.Exists(Home));
	}

	[Fact]
	public void The_clones_are_kept_in_the_folder_of_the_app_once_there_is_one()
	{
		using var assets = Host("own/assets").Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(Hair)).Commit("2024-01-10");
		assets.Import();
		Directory.CreateDirectory(Home);

		Generate("--github", "own/assets", "--no-lods");

		Assert.NotEmpty(Directory.EnumerateDirectories(Home, ".git", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }));
	}

	[Theory]
	[InlineData("--github", "own/missing", "--no-lods")]
	[InlineData("--local", "missing", "--no-lods")]
	public void A_repository_that_cannot_be_opened_is_named(string option, string repository, string lods)
	{
		var run = Run("gen-data", option, repository, lods, "-o", Output, "--cache", Clones);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(repository, run.Output + run.Errors);
		Assert.False(File.Exists(Output));
	}

	[Theory]
	[InlineData("ZZMI-FixerData.bin")]
	[InlineData("ZZMI-FixerData.json", "--json")]
	public void The_file_goes_to_the_current_folder_when_none_is_named(string file, params string[] options)
	{
		using var assets = new LocalRepository().Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(Hair)).Commit("2024-01-10");

		var run = Run(["gen-data", "--local", assets.Import(), "--no-lods", .. options]);

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(file, run.Output);
		Assert.Equal("Rhea", FixerDataStore.Load(Path.Combine(_folder.Path, file)).Characters.Single().Name);
	}

	[Theory]
	[InlineData("Rhea|Orion")]
	[InlineData("Orion", "--characters", "orion")]
	[InlineData("Clerk", "--categories", "NPCData")]
	[InlineData("Rhea|Orion|Clerk", "--categories", "PlayerCharacterData, NPCData")]
	public void Only_the_chosen_characters_are_read(string expected, params string[] options)
	{
		using var assets = new LocalRepository()
			.Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(Hair))
			.Write(DataGenerator.FileOf("Orion"), DumpedComponent.HashJson(new DumpedComponent("Hair", 2)))
			.Write("NPCData/Clerk/hash.json", DumpedComponent.HashJson(new DumpedComponent("Hair", 3)))
			.Commit("2024-01-10");

		var data = Generate(["--local", assets.Import(), "--no-lods", .. options]);

		Assert.Equal(expected.Split('|').Order(), data.Characters.Select(character => character.Name).Order());
	}

	private LocalRepository Host(string repository, string branch = "main") => new(Path.Combine(Hosting, repository + ".git"), branch);

	private FixerDatabase Generate(params string[] options)
	{
		var run = Run(["gen-data", "-o", Output, "--no-geometry", .. options]);
		Assert.True(run.ExitCode == 0, run.Output + run.Errors);

		return FixerDataStore.Load(Output);
	}

	private RunOutcome Run(params string[] arguments) => new HubProcess
	{
		Home = Home,
		Folder = _folder.Path,
		Variables = new Dictionary<string, string>
		{
			["GIT_CONFIG_COUNT"] = "1",
			["GIT_CONFIG_KEY_0"] = $"url.{new Uri(Hosting + Path.DirectorySeparatorChar).AbsoluteUri}.insteadOf",
			["GIT_CONFIG_VALUE_0"] = "https://github.com/",
			["TMPDIR"] = Temporary,
			["TEMP"] = Temporary,
			["TMP"] = Temporary,
		},
	}.Run(arguments);
}
