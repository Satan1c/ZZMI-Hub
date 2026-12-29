using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class BackupTests : IDisposable
{
	private const string Mod = "a/mod.ini";
	private const string Buffer = "a/body.buf";
	private const string NewVersion = "; version 2\n" + OutdatedMods.Ini;

	private readonly OutdatedMods _mods = new(Mod);

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void A_second_run_makes_no_further_backup()
	{
		var before = _mods.Files();
		_mods.Run("hash");
		var backups = _mods.Files().Keys;

		new StepRun(_mods).Then("a", StepActions.Edit).Commit();
		Assert.Equal(backups, _mods.Files().Keys);

		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void The_first_original_comes_back_whatever_was_written_since()
	{
		_mods.Run("hash");
		_mods.Write(Mod, NewVersion);
		_mods.Run("hash");
		Assert.True(_mods.IsUpdated(Mod));
		_mods.Write(Mod, "; my own line\n");

		Restore();

		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));
		Assert.Equal([Mod], _mods.Files().Keys);
	}

	[Fact]
	public void A_later_run_backs_up_the_further_files_that_it_changes()
	{
		_mods.Write(Buffer, "old");
		var before = _mods.Files();
		_mods.Run("hash");
		Assert.DoesNotContain(Buffer + ".back", _mods.Files().Keys);

		WriteBuffer("new");
		Assert.Equal("old", _mods.Read(Buffer + ".back"));

		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_backup_that_came_with_a_mod_is_the_backup()
	{
		_mods.Write(Mod + ".back", "; the author's original");

		using (new LockedFile(_mods.PathOf(Mod + ".back")))
			Assert.Equal(0, _mods.Run("hash").ExitCode);

		Assert.True(_mods.IsUpdated(Mod));
		Assert.Equal("; the author's original", _mods.Read(Mod + ".back"));

		Restore();
		Assert.Equal("; the author's original", _mods.Read(Mod));
		Assert.Equal([Mod], _mods.Files().Keys);
	}

	[Fact]
	public void Numbered_backups_and_kept_files_of_earlier_versions_are_left_alone()
	{
		_mods.Write(Mod + ".back.1", "older");
		_mods.Write(Mod + ".before-restore", "kept");
		var before = _mods.Files();

		_mods.Run("hash");
		Restore();

		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_deleted_file_that_a_run_makes_again_gets_its_original_back()
	{
		_mods.Write(Buffer, "old");
		var before = _mods.Files();
		WriteBuffer("new");
		File.Delete(_mods.PathOf(Buffer));

		WriteBuffer("made again");
		Restore();

		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_renamed_file_stays_beside_the_original_of_its_old_name()
	{
		_mods.Run("hash");
		var output = _mods.Read(Mod);
		File.Move(_mods.PathOf(Mod), _mods.PathOf("a/renamed.ini"));

		new StepRun(_mods).Then("a", StepActions.Edit).Commit();
		Restore();

		Assert.Equal((OutdatedMods.Ini, output), (_mods.Read(Mod), _mods.Read("a/renamed.ini")));
		Assert.Equal([Mod, "a/renamed.ini"], _mods.Files().Keys);
	}

	[Theory]
	[InlineData("mod.ini.back")]
	[InlineData("mod.ini.before-restore")]
	[InlineData("zzmi-hub-backups.txt")]
	public void A_mod_that_would_change_a_kept_file_fails(string name)
	{
		_mods.Write($"a/{name}", "kept");

		var result = new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf($"a/{name}"), "new")).Commit();

		Assert.Equal("kept", _mods.Read($"a/{name}"));
		Assert.Contains(result.Mods[0].Report.Entries, entry => entry.Level == ReportLevel.Error);
	}

	private void WriteBuffer(string text) => new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(Buffer), text)).Commit();

	private RunOutcome Restore() => HubProgram.Run("restore", _mods.Folder);
}
