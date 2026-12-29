using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed partial class UnknownOptionTests
{
	private const string Unknown = "--no-such-option";

	[Theory]
	[MemberData(nameof(HelpTests.EachCommand), MemberType = typeof(HelpTests))]
	public void Each_command_knows_the_options_it_explains_and_no_other(string command)
	{
		var explained = OptionRegex().Matches(HubProgram.Run(command, "--help").Output).Select(option => option.Value + "=1");
		string[] tools = command == "run" ? ["hash"] : [];

		var run = HubProgram.Run([command, .. tools, .. explained, Unknown]);

		Assert.Equal(1, run.ExitCode);
		Assert.Equal(Language.English.Sentence(Message.Of(MessageCode.UnknownOptions, command, Unknown)), run.Output.Trim());
	}

	[Theory]
	[InlineData("--dry-run")]
	[InlineData("-n")]
	[InlineData("-dry-run")]
	public void Restore_has_no_dry_run_and_changes_nothing(string option)
	{
		using var mods = new OutdatedMods("mod.ini");
		mods.Run("hash");
		var before = mods.Files();

		var run = HubProgram.Run("restore", mods.Folder, option);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("-dry-run", run.Output);
		FileSet.AssertEqual(before, mods.Files());
	}

	[Fact]
	public void A_mistyped_option_with_one_dash_does_not_pass_for_a_path()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("hash", "-dry-run");

		Assert.Equal(1, run.ExitCode);
		Assert.False(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void The_menu_refuses_an_unknown_option_too()
	{
		using var mods = new OutdatedMods("mod.ini");
		mods.Run("hash");

		var run = new HubProcess { Input = $"restore\n{mods.Folder}\n--dry-run\n" }.Run();

		Assert.Equal(1, run.ExitCode);
		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[GeneratedRegex(@"(?<=[\s\[])--[a-z][a-z.-]*")]
	private static partial Regex OptionRegex();
}
