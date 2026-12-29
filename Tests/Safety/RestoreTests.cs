using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class RestoreTests : IDisposable
{
	private readonly OutdatedMods _mods = new("a/mod.ini");

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void Files_that_runs_created_are_removed()
	{
		var before = _mods.Files();
		Create("first");
		Create("changed by a second run");

		Restore();

		Assert.Equal(before, _mods.Files());
	}

	[Fact]
	public void A_file_that_runs_created_gets_no_backup()
	{
		Create("first");
		Create("changed by a second run");

		Assert.DoesNotContain("a/created.buf.back", _mods.Files().Keys);
	}

	[Fact]
	public void Files_that_version_0_1_0_listed_as_created_are_left_and_named()
	{
		_mods.Write("kept.txt", "kept");
		_mods.Write("a/created.buf", "copied");
		_mods.Write("a/zzmi-hub-created.txt", "../kept.txt\ncreated.buf\n");

		var run = Restore();

		Assert.Equal(["a/created.buf", "a/mod.ini", "kept.txt"], _mods.Files().Keys);
		Assert.Contains("created.buf", run.Output);
		Assert.Contains("../kept.txt", run.Output);
	}

	[Fact]
	public void A_created_file_goes_even_when_an_ini_names_it()
	{
		Create("first");
		_mods.Write("a/mod.ini", OutdatedMods.Ini + "[ResourceCreated]\nfilename = created.buf\n");

		Restore();

		Assert.Equal(["a/mod.ini"], _mods.Files().Keys);
	}

	[Theory]
	[InlineData("the author's")]
	[InlineData("FIRST")]
	public void A_created_file_that_was_replaced_since_is_left_and_named(string theirs)
	{
		Create("first");
		WriteLater("a/created.buf", theirs);

		var run = Restore();

		Assert.Equal(theirs, _mods.Read("a/created.buf"));
		Assert.Contains("created.buf", run.Output);
		Assert.Equal(0, run.ExitCode);
	}

	[Fact]
	public void A_created_file_that_a_newer_version_ships_is_backed_up()
	{
		Create("first");
		WriteLater("a/created.buf", "the author's");
		Create("second");

		Restore();

		Assert.Equal("the author's", _mods.Read("a/created.buf"));
	}

	[Fact]
	public void A_created_file_goes_even_when_a_run_without_backups_changed_it()
	{
		var before = _mods.Files();
		Create("first");
		Create("changed by a second run", new CommitOptions { Backup = false });

		Restore();

		Assert.Equal(before, _mods.Files());
	}

	[Fact]
	public void A_link_with_the_name_of_a_created_file_stays()
	{
		Create("first");
		File.Move(_mods.PathOf("a/created.buf"), _mods.PathOf("a/moved.buf"));
		Link.ToFile(_mods.PathOf("a/created.buf"), _mods.PathOf("a/moved.buf"));

		Restore();

		Assert.Equal(["a/created.buf", "a/mod.ini", "a/moved.buf"], _mods.Files().Keys);
	}

	[Fact]
	public void Without_backups_a_restore_changes_nothing()
	{
		_mods.Run("hash", "--no-backup");
		var before = _mods.Files();

		Assert.Equal(0, Restore().ExitCode);

		Assert.Equal(before, _mods.Files());
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void After_its_backup_was_lost_a_file_gets_a_new_one_from_the_next_run(bool restoredBefore)
	{
		_mods.Run("hash");
		File.Delete(_mods.PathOf("a/mod.ini.back"));
		var before = _mods.Read("a/mod.ini");

		if (restoredBefore)
			Assert.Equal(1, Restore().ExitCode);

		new StepRun(_mods).Then("a", StepActions.Edit).Commit();
		Assert.Equal(before, _mods.Read("a/mod.ini.back"));

		Assert.Equal(0, Restore().ExitCode);
		Assert.Equal(before, _mods.Read("a/mod.ini"));
	}

	[Fact]
	public void A_mod_with_a_file_that_cannot_be_replaced_is_not_restored_in_part()
	{
		_mods.Write("a/parts/body.buf", "old");
		_mods.Write("c/mod.ini", OutdatedMods.Ini);
		var before = _mods.Files();
		new StepRun(_mods).ThenAll(StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("a/parts/body.buf"), "new")).Commit();
		var repaired = _mods.Files();

		RunOutcome refused;
		using (FixedFile.Hold(_mods.PathOf("a/parts/body.buf")))
			refused = Restore();

		Assert.Equal(1, refused.ExitCode);
		Assert.Contains("body.buf", refused.Output);
		Assert.Equal(repaired.Where(InModA), _mods.Files().Where(InModA));
		Assert.Equal(OutdatedMods.Ini, _mods.Read("c/mod.ini"));

		Assert.Equal(0, Restore().ExitCode);
		Assert.Equal(before, _mods.Files());
	}

	[Theory]
	[InlineData("DISABLEDmod.ini")]
	[InlineData("disabled_Mod.ini")]
	[InlineData("DISABLED mod.ini")]
	public void A_mod_with_an_ini_that_was_disabled_since_stays_as_it_is(string disabled)
	{
		_mods.Write("a/parts/body.buf", "old");
		_mods.Write("c/mod.ini", OutdatedMods.Ini);
		var before = _mods.Files();
		new StepRun(_mods).ThenAll(StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("a/parts/body.buf"), "new")).Commit();
		Create("created");
		File.Move(_mods.PathOf("a/mod.ini"), _mods.PathOf($"a/{disabled}"));
		var repaired = _mods.Files();

		var refused = Restore();

		Assert.Equal(1, refused.ExitCode);
		Assert.Contains("rename that file back first", refused.Output);
		Assert.Equal(repaired.Where(InModA), _mods.Files().Where(InModA));
		Assert.Equal(OutdatedMods.Ini, _mods.Read("c/mod.ini"));

		File.Move(_mods.PathOf($"a/{disabled}"), _mods.PathOf("a/mod.ini"));

		Assert.Equal(0, Restore().ExitCode);
		Assert.Equal(before, _mods.Files());
	}

	[Theory]
	[InlineData("DISABLED_BACKUP_mod.ini")]
	[InlineData("DISABLED submod.ini")]
	public void A_disabled_ini_of_another_name_does_not_stop_a_restore(string other)
	{
		_mods.Run("hash");
		File.Delete(_mods.PathOf("a/mod.ini"));
		_mods.Write($"a/{other}", OutdatedMods.Ini);

		Assert.Equal(0, Restore().ExitCode);

		Assert.Equal(OutdatedMods.Ini, _mods.Read("a/mod.ini"));
	}

	[Fact]
	public void A_backup_is_kept_until_its_file_could_be_restored()
	{
		_mods.Run("hash");

		RunOutcome refused;
		using (FixedFile.Hold(_mods.PathOf("a/mod.ini")))
			refused = Restore();

		Assert.Equal(1, refused.ExitCode);
		Assert.Equal(OutdatedMods.Ini, _mods.Read("a/mod.ini.back"));
		Assert.Equal(0, Restore().ExitCode);
		Assert.Equal(OutdatedMods.Ini, _mods.Read("a/mod.ini"));
	}

	[Theory]
	[InlineData("a/mod.ini")]
	[InlineData("a/body.buf")]
	public void A_read_only_file_is_changed_and_comes_back_read_only(string file)
	{
		_mods.Write("a/body.buf", "old");
		var before = _mods.Files();
		var path = _mods.PathOf(file);
		File.SetAttributes(path, FileAttributes.ReadOnly);

		new StepRun(_mods).Then("a", StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("a/body.buf"), "new")).Commit();
		Assert.Contains(StepActions.EditMark, _mods.Read("a/mod.ini"));
		Assert.Equal("new", _mods.Read("a/body.buf"));

		var run = Restore();
		var attributes = File.GetAttributes(path);
		File.SetAttributes(path, FileAttributes.Normal);

		Assert.Equal(0, run.ExitCode);
		Assert.True(attributes.HasFlag(FileAttributes.ReadOnly));
		FileSet.AssertEqual(before, _mods.Files());
	}

	private static bool InModA(KeyValuePair<string, byte[]> file) => file.Key.StartsWith("a/", StringComparison.Ordinal);

	private RunOutcome Restore() => HubProgram.Run("restore", _mods.Folder);

	private void Create(string text, CommitOptions? options = null) =>
		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf("a/created.buf"), text)).Commit(options);

	private void WriteLater(string file, string text)
	{
		var written = File.GetLastWriteTimeUtc(_mods.PathOf(file));

		_mods.Write(file, text);
		File.SetLastWriteTimeUtc(_mods.PathOf(file), written.AddMinutes(1));
	}
}
