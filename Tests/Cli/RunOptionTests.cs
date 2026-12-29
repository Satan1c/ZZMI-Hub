using System.Text.Json;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class RunOptionTests
{
	private const string DisabledMod = "DISABLED mod.ini";
	private const string UnusedVariable = "[Constants]\nglobal $unused = 1\n\n[Present]\npost $other = 1\n";

	[Fact]
	public void A_run_updates_the_mods_and_names_what_changed()
	{
		using var mods = new OutdatedMods("Vega/mod.ini");

		var run = mods.Run("hash");

		Assert.Equal(0, run.ExitCode);
		Assert.Empty(run.Errors);
		Assert.Contains("Vega/mod.ini", run.Output.Replace('\\', '/'));
		Assert.Contains(OutdatedMods.NewHash, run.Output);
		Assert.True(mods.IsUpdated("Vega/mod.ini"));
	}

	[Theory]
	[InlineData("--dry-run")]
	[InlineData("-n")]
	[InlineData("--Dry-Run")]
	public void A_dry_run_names_the_changes_and_writes_nothing(string option)
	{
		using var mods = new OutdatedMods("mod.ini");
		var before = mods.Files();

		var run = mods.Run("hash", option);

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(OutdatedMods.NewHash, run.Output);
		FileSet.AssertEqual(before, mods.Files());
	}

	[Fact]
	public void Without_backups_no_original_is_kept()
	{
		using var mods = new OutdatedMods("mod.ini");

		mods.Run("hash", "--no-backup");

		Assert.True(mods.IsUpdated("mod.ini"));
		Assert.Equal(["mod.ini"], mods.Files().Keys);
	}

	[Fact]
	public void Refreshing_backups_keeps_the_files_as_they_are_now()
	{
		using var mods = new OutdatedMods("mod.ini");
		new StepRun(mods).ThenAll(StepActions.Edit).Commit();
		var now = mods.Read("mod.ini");

		mods.Run("hash", "--refresh-backups");

		Assert.Equal(now, mods.Read("mod.ini.back"));
		Assert.Equal(["mod.ini", "mod.ini.back", "zzmi-hub-backups.txt"], mods.Files().Keys);
	}

	[Fact]
	public void Refreshing_backups_without_backups_is_refused()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("hash", "--no-backup", "--refresh-backups");

		Assert.Equal(1, run.ExitCode);
		Assert.False(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Disabled_mods_are_left_alone()
	{
		using var mods = new OutdatedMods("mod.ini", DisabledMod);

		mods.Run("hash");

		Assert.True(mods.IsUpdated("mod.ini"));
		Assert.False(mods.IsUpdated(DisabledMod));
	}

	[Fact]
	public void Disabled_mods_are_updated_on_request()
	{
		using var mods = new OutdatedMods(DisabledMod);

		mods.Run("hash", "--include-disabled");

		Assert.True(mods.IsUpdated(DisabledMod));
	}

	[Theory]
	[InlineData("--verbose")]
	[InlineData("-v")]
	public void Details_are_shown_only_on_request(string option)
	{
		using var mods = new OutdatedMods();
		mods.Write("mod.ini", UnusedVariable);

		var plain = mods.Run("format", "--dry-run");
		var verbose = mods.Run("format", "--dry-run", option);

		Assert.DoesNotContain("$unused", plain.Output);
		Assert.Contains("$unused", verbose.Output);
	}

	[Fact]
	public void The_json_report_is_the_only_output()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("hash", "--json");

		using var report = JsonDocument.Parse(run.Output);
		Assert.Empty(run.Errors);
		Assert.Equal(mods.PathOf("mod.ini"), report.RootElement.GetProperty("written")[0].GetString());
		Assert.Equal(mods.PathOf("mod.ini.back"), report.RootElement.GetProperty("backedUp")[0].GetString());
	}

	[Fact]
	public void The_data_file_has_a_short_option()
	{
		using var mods = new OutdatedMods("mod.ini");

		HubProgram.Run("hash", mods.Folder, "-d", mods.Data);

		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void A_value_may_follow_an_equals_sign()
	{
		using var mods = new OutdatedMods("mod.ini");

		HubProgram.Run("hash", $"--data={mods.Data}", mods.Folder);

		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void An_unknown_option_is_named_and_nothing_runs()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("hash", "--dryrun");

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("--dryrun", run.Output);
		Assert.False(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void A_value_that_an_option_does_not_have_is_refused()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("fix", "--mode", "sideways");

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("--mode", run.Output);
		Assert.False(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void An_option_can_be_meant_for_one_tool()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("fix", "--texcoord.mode", "sideways");

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("--mode", run.Output);
	}

	[Fact]
	public void Without_a_path_the_current_folder_is_used()
	{
		using var mods = new OutdatedMods("mod.ini");

		new HubProcess { Folder = mods.Folder }.Run("hash", "--data", mods.Data);

		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void A_single_ini_can_be_named_instead_of_a_folder()
	{
		using var mods = new OutdatedMods("one.ini", "two.ini");

		HubProgram.Run("hash", mods.PathOf("one.ini"), "--data", mods.Data);

		Assert.True(mods.IsUpdated("one.ini"));
		Assert.False(mods.IsUpdated("two.ini"));
	}

	[Fact]
	public void A_folder_that_is_not_there_is_named()
	{
		using var mods = new OutdatedMods();
		var missing = mods.PathOf("missing");

		var run = HubProgram.Run("hash", missing, "--data", mods.Data);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(missing, run.Output);
	}

	[Fact]
	public void A_run_that_needs_data_says_where_it_looked()
	{
		using var mods = new OutdatedMods("mod.ini");
		var missing = Path.Combine(mods.Install, "missing.bin");

		var run = HubProgram.Run("hash", mods.Folder, "--data", missing);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(missing, run.Output);
		Assert.Contains("gen-data", run.Output);
	}

	[Fact]
	public void A_mod_that_cannot_be_read_fails_the_run_but_not_the_other_mods()
	{
		using var mods = new OutdatedMods("held/mod.ini", "free/mod.ini");

		RunOutcome run;
		using (new FileStream(mods.PathOf("held/mod.ini"), FileMode.Open, FileAccess.Read, FileShare.None))
			run = mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.Contains("held/mod.ini", run.Output.Replace('\\', '/'));
		Assert.True(mods.IsUpdated("free/mod.ini"));
		Assert.False(mods.IsUpdated("held/mod.ini"));
	}
}
