using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class HelpTests
{
	private static readonly string[] Commands =
	[
		"fix", "info", "lint", "format", "split", "texcoord", "blend", "hash", "slotfix", "dhash", "ttl", "lod", "layout",
		"run", "tools", "analyze", "slotfix-check", "restore", "gen-data", "convert-data", "presets", "messages", "lsp",
	];

	public static TheoryData<string> EachCommand => [.. Commands];

	[Theory]
	[InlineData("-h")]
	[InlineData("--help")]
	[InlineData("help")]
	public void Help_lists_every_command(string argument)
	{
		var run = HubProgram.Run(argument);

		Assert.Equal(0, run.ExitCode);
		Assert.Equal(Commands.Order(), Listed(run.Output).Order());
	}

	[Fact]
	public void The_version_is_all_that_is_printed()
	{
		var run = HubProgram.Run("--version");

		Assert.Equal(0, run.ExitCode);
		Assert.Matches(@"^\d+\.\d+\.\d+\s*$", run.Output);
	}

	[Fact]
	public void An_unknown_command_is_named_and_the_help_follows()
	{
		var run = HubProgram.Run("fxi");

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("fxi", run.Output);
		Assert.Equal(Commands.Order(), Listed(run.Output).Order());
	}

	[Theory]
	[MemberData(nameof(EachCommand))]
	public void Every_command_explains_its_options_on_request(string command)
	{
		var run = HubProgram.Run(command, "--help");

		Assert.Equal(0, run.ExitCode);
		Assert.StartsWith($"ZZMI-Hub {command}", run.Output);
	}

	[Theory]
	[InlineData("--help")]
	[InlineData("-h")]
	public void Asking_for_the_options_of_a_command_runs_nothing(string argument)
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("hash", argument);

		Assert.Equal(0, run.ExitCode);
		Assert.False(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void The_case_of_a_command_does_not_matter()
	{
		using var mods = new OutdatedMods("mod.ini");

		mods.Run("Hash");

		Assert.True(mods.IsUpdated("mod.ini"));
	}

	private static IEnumerable<string> Listed(string help) =>
		help.Split('\n').Where(line => line.StartsWith("  ", StringComparison.Ordinal)).Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0]);
}
