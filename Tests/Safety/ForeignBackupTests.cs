using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class ForeignBackupTests : IDisposable
{
	private const string Mod = "a/mod.ini";
	private const string Buffer = "a/body.buf";
	private const string Notes = "a/notes.txt";

	private readonly OutdatedMods _mods = new(Mod);

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void A_backup_of_a_file_that_no_run_changed_is_left_alone_and_counted()
	{
		_mods.Write(Notes, "current");
		_mods.Write(Notes + ".back", "older");
		var before = _mods.Files();
		_mods.Run("hash");

		var run = Restore();

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(Sentence(MessageCode.BackupsUnlisted, 1), run.Output);
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_mod_with_nothing_but_such_backups_is_no_error_and_stays_as_it_is()
	{
		_mods.Write(Mod + ".back", "older");
		_mods.Write(Notes + ".back", "older");
		var before = _mods.Files();

		var run = Restore();

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(Sentence(MessageCode.NothingRestored, 2), run.Output);
		Assert.DoesNotContain(Sentence(MessageCode.NothingToRestore), run.Output);
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Of_the_backups_that_came_with_a_mod_only_those_of_changed_files_come_back(bool backup)
	{
		_mods.Write(Notes + ".back", "older");
		_mods.Write(Buffer, "current");
		_mods.Write(Buffer + ".back", "older");

		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(Buffer), "new")).Commit(new CommitOptions { Backup = backup });
		Restore();

		Assert.Equal("older", _mods.Read(Buffer));
		Assert.Equal([Buffer, Mod, Notes + ".back"], _mods.Files().Keys);
	}

	[Fact]
	public void The_backup_that_came_without_its_file_comes_back_once_a_run_made_the_file()
	{
		_mods.Write(Buffer + ".back", "older");

		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(Buffer), "new")).Commit();
		Restore();

		Assert.Equal("older", _mods.Read(Buffer));
	}

	[Fact]
	public void A_stop_between_a_new_backup_and_the_change_brings_no_older_backup_back()
	{
		_mods.Write(Mod + ".back", "older");
		new BackupStore(refresh: true).Save(_mods.PathOf(Mod), staged: _mods.PathOf(Mod));

		Restore();

		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));
	}

	[Fact]
	public void A_list_of_version_0_1_0_stays_while_there_are_such_backups()
	{
		_mods.Write(Mod + ".back", "older");
		_mods.Write("a/zzmi-hub-created.txt", "created.buf\n");
		var before = _mods.Files();

		Restore();

		FileSet.AssertEqual(before, _mods.Files());
	}

	private string Sentence(MessageCode code, params object[] arguments) => Language.English.Sentence(Message.Of(code, [.. arguments, _mods.Folder]));

	private RunOutcome Restore() => HubProgram.Run("restore", _mods.Folder);
}
