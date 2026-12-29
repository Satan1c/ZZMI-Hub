using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class InteractiveMenuTests
{
	[Fact]
	public void The_menu_asks_for_a_command_a_folder_and_options()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = Answer("hash", mods.Folder, $"--no-backup --data {mods.Data}");

		Assert.Equal(0, run.ExitCode);
		Assert.True(mods.IsUpdated("mod.ini"));
		Assert.Equal(["mod.ini"], mods.Files().Keys);
	}

	[Fact]
	public void A_dragged_folder_may_be_in_quotes()
	{
		using var mods = new OutdatedMods("mod.ini");

		Answer("hash", $"\"{mods.Folder}\"", $"--data {mods.Data}");

		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Empty_answers_fix_the_current_folder()
	{
		using var mods = new OutdatedMods("mod.ini");
		File.Copy(mods.Data, mods.PathOf("ZZMI-FixerData.json"));

		var run = new HubProcess { Folder = mods.Folder, Input = "\n\n\n" }.Run();

		Assert.Equal(0, run.ExitCode);
		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void The_end_of_the_input_counts_as_empty_answers()
	{
		using var mods = new OutdatedMods();

		Assert.Equal(1, new HubProcess { Folder = mods.Folder }.Run().ExitCode);
	}

	[Fact]
	public void An_unknown_command_fails()
	{
		var run = Answer("fxi");

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("fxi", run.Output);
	}

	private static RunOutcome Answer(params string[] answers) => new HubProcess { Input = string.Concat(answers.Select(answer => answer + "\n")) }.Run();
}
