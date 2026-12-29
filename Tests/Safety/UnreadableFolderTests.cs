using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class UnreadableFolderTests : IDisposable
{
	private readonly OutdatedMods _mods = new("closed/deep/mod.ini", "free/mod.ini");

	public void Dispose() => _mods.Dispose();

	private string Closed => _mods.PathOf("closed");

	[Fact]
	public void A_restore_names_it_and_puts_back_the_other_mods()
	{
		_mods.Run("hash");
		RunOutcome run;

		using (new UnlistableFolder(Closed))
			run = HubProgram.Run("restore", _mods.Folder);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(Closed, run.Output);
		Assert.False(_mods.IsUpdated("free/mod.ini"));
		Assert.True(_mods.IsUpdated("closed/deep/mod.ini"));
	}

	[Theory]
	[InlineData("parted/parts/body.buf", "parts/body.buf")]
	[InlineData("shared/body.buf", @"..\SHARED\body.buf")]
	public void A_restore_leaves_a_mod_whole_that_has_files_in_it(string buffer, string name)
	{
		_mods.Write(buffer, "old");
		_mods.Write("parted/mod.ini", OutdatedMods.Ini + $"[ResourceBody]\nfilename = {name}\n");
		var original = _mods.Files();
		new StepRun(_mods).ThenAll(StepActions.Edit).Then("parted", StepActions.Write(_mods.PathOf(buffer), "new")).Commit();
		var repaired = _mods.Files();
		RunOutcome run;

		using (new UnlistableFolder(Path.GetDirectoryName(_mods.PathOf(buffer))!))
			run = HubProgram.Run("restore", _mods.Folder);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(Path.GetDirectoryName(_mods.PathOf(buffer))!, run.Output);
		Assert.Equal(repaired["parted/mod.ini"], _mods.Files()["parted/mod.ini"]);
		Assert.Equal(original["free/mod.ini"], _mods.Files()["free/mod.ini"]);

		Assert.Equal(0, HubProgram.Run("restore", _mods.Folder).ExitCode);
		FileSet.AssertEqual(original, _mods.Files());
	}

	[Fact]
	public void A_run_that_renews_the_backups_goes_on_with_the_other_mods()
	{
		_mods.Run("hash", "--no-backup");
		_mods.Write("free/mod.ini", OutdatedMods.Ini);
		using var _ = new UnlistableFolder(Closed);

		var run = _mods.Run("hash", "--refresh-backups");

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(Closed, run.Output);
		Assert.True(_mods.IsUpdated("free/mod.ini"));
	}

	[Theory]
	[InlineData("")]
	[InlineData("free")]
	public void A_run_that_reads_the_installation_names_it_and_checks_the_other_mods(string opened)
	{
		using var _ = new UnlistableFolder(Closed);

		var run = HubProgram.Run("lint", _mods.PathOf(opened), "--data", _mods.Data);

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(Closed, run.Output);
	}

	[Fact]
	public void A_name_that_it_may_define_is_not_reported_as_missing()
	{
		_mods.Write("free/mod.ini", "[CommandListDraw]\nrun = CommandList\\Gone\\Draw\n$\\Gone\\value = 1\n");
		Assert.Contains(Lint(), message => message.Code == MessageCode.NamespaceMissing);

		using var _ = new UnlistableFolder(Closed);

		Assert.DoesNotContain(Lint(), message => message.Level == ReportLevel.Error);
	}

	[Fact]
	public void An_include_from_it_does_not_stop_the_other_mods()
	{
		File.AppendAllText(Path.Combine(_mods.Install, "d3dx.ini"), "include = Mods\\closed\\deep\\MOD.ini\n");
		using var _ = new UnlistableFolder(Closed);

		Assert.DoesNotContain(Lint(), message => message.Level == ReportLevel.Error);
	}

	[Fact]
	public void An_analysis_names_it()
	{
		using var _ = new UnlistableFolder(Closed);

		Assert.Contains($"{(int)MessageCode.FolderLeftOut}", HubProgram.Run("analyze", _mods.Folder).Output);
	}

	[Fact]
	public void A_disabled_one_is_named_only_when_disabled_mods_are_wanted()
	{
		_mods.Write("DISABLED old/mod.ini", OutdatedMods.Ini);
		using var _ = new UnlistableFolder(_mods.PathOf("DISABLED old"));

		Assert.DoesNotContain("DISABLED old", _mods.Run("hash").Output);
		Assert.Contains("DISABLED old", _mods.Run("hash", "--include-disabled").Output);
	}

	[Fact]
	public void Only_the_mod_that_needs_files_from_it_fails()
	{
		_mods.Write("unreadable/mod.ini", UnreadableModTests.NestedTooDeep);
		_mods.Write("needy/mod.ini", OutdatedMods.Ini + "[ResourceBody]\ntype = Buffer\nfilename = ..\\closed\\deep\\body.buf\n");
		using var _ = new UnlistableFolder(Closed);

		var failed = Lint().Where(message => message.Level == ReportLevel.Error).Select(message => message.Entry!);

		Assert.Collection(
			failed.Order(),
			entry => Assert.StartsWith(_mods.PathOf("needy"), entry),
			entry => Assert.StartsWith(_mods.PathOf("unreadable"), entry));
	}

	private List<ReportedMessage> Lint() => RunReport.Read(_mods.Run("lint", "--json").Output);
}
