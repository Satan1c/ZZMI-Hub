using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class UnlistableModTests : IDisposable
{
	private const string List = "a/zzmi-hub-backups.txt";
	private static readonly CommitOptions Refresh = new() { RefreshBackups = true };

	private readonly OutdatedMods _mods = new("a/mod.ini", "b/mod.ini", "c/mod.ini");

	public void Dispose() => _mods.Dispose();

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_mod_whose_list_cannot_be_read_is_named_and_the_others_are_changed(bool refresh)
	{
		EditAll();
		var before = FilesOfA();

		using (new LockedFile(_mods.PathOf(List)))
			AssertLeftAlone(["a"], EditAll(Refresh with { RefreshBackups = refresh }));

		FileSet.AssertEqual(before, FilesOfA());
		Assert.Equal(2, Edits("b/mod.ini"));
		Assert.Equal(2, Edits("c/mod.ini"));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_mod_whose_list_cannot_be_written_is_named_and_the_others_are_changed(bool refresh)
	{
		Directory.CreateDirectory(_mods.PathOf(List));
		var before = FilesOfA();

		AssertLeftAlone(["a"], EditAll(Refresh with { RefreshBackups = refresh }));

		FileSet.AssertEqual(before, FilesOfA());
		Assert.Equal((1, 1), (Edits("b/mod.ini"), Edits("c/mod.ini")));
	}

	[Fact]
	public void A_mod_whose_list_is_locked_gets_no_new_file()
	{
		EditAll();
		var before = FilesOfA();

		using (StuckFile.Locked(_mods.PathOf(List)))
			AssertLeftAlone(["a"], EditAll(Refresh));

		FileSet.AssertEqual(before, FilesOfA());
		Assert.Equal((2, 2), (Edits("b/mod.ini"), Edits("c/mod.ini")));
	}

	[Fact]
	public void A_file_with_a_backup_that_came_with_the_mod_needs_an_entry_without_backups_too()
	{
		_mods.Write("a/mod.ini.back", "the author's");
		Directory.CreateDirectory(_mods.PathOf(List));

		AssertLeftAlone(["a"], EditAll(new CommitOptions { Backup = false }));

		Assert.Equal(OutdatedMods.Ini, _mods.Read("a/mod.ini"));
	}

	[Fact]
	public void A_list_beside_one_file_of_a_mod_holds_back_the_whole_mod()
	{
		_mods.Write("a/buffers/body.buf", "old");
		Directory.CreateDirectory(_mods.PathOf("a/buffers/zzmi-hub-backups.txt"));
		var before = FilesOfA();

		var result = new StepRun(_mods).ThenAll(StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("a/buffers/body.buf"), "new")).Commit();

		AssertLeftAlone(["a"], result);
		FileSet.AssertEqual(before, FilesOfA());
	}

	[Fact]
	public void Mods_built_on_its_changes_are_left_alone_with_it()
	{
		_mods.Write("shared.buf", "old");
		Directory.CreateDirectory(_mods.PathOf(List));

		var result = new StepRun(_mods)
			.Then("a", StepActions.Write(_mods.PathOf("shared.buf"), "new"))
			.Then("b", StepActions.Append(_mods.PathOf("shared.buf")))
			.ThenAll(StepActions.Edit)
			.Commit();

		AssertLeftAlone(["a", "b"], result);
		Assert.Equal("old", _mods.Read("shared.buf"));
		Assert.Equal((0, 0, 1), (Edits("a/mod.ini"), Edits("b/mod.ini"), Edits("c/mod.ini")));
	}

	[Fact]
	public void A_refresh_leaves_a_mod_alone_when_the_list_of_an_unchanged_file_cannot_be_read()
	{
		_mods.Write("shared/body.buf", "old");
		_mods.Write("a/mod.ini", OutdatedMods.Ini + "[ResourceBody]\nfilename = ../shared/body.buf\n");
		new StepRun(_mods).ThenAll(StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("shared/body.buf"), "new")).Commit();
		var before = FilesOfA();

		using (new LockedFile(_mods.PathOf("shared/zzmi-hub-backups.txt")))
			AssertLeftAlone(["a"], EditAll(Refresh));

		FileSet.AssertEqual(before, FilesOfA());
		Assert.Equal(2, Edits("b/mod.ini"));
	}

	[Theory]
	[InlineData("a/mod.ini")]
	[InlineData("a/body.buf")]
	[InlineData("a/buffers/body.buf")]
	public void A_refresh_leaves_a_mod_alone_when_a_backup_cannot_be_replaced_or_removed(string file)
	{
		_mods.Write("a/body.buf", "old");
		_mods.Write("a/buffers/body.buf", "old");
		new StepRun(_mods)
			.ThenAll(StepActions.Edit)
			.Then("a", StepActions.Write(_mods.PathOf("a/body.buf"), "new"))
			.Then("a", StepActions.Write(_mods.PathOf("a/buffers/body.buf"), "new"))
			.Commit();
		var before = FilesOfA();

		using (StuckFile.Locked(_mods.PathOf(file + ".back")))
		{
			var refusal = Assert.Single(EditAll(Refresh).Mods.SelectMany(mod => mod.Report.Entries), entry => entry.Level == ReportLevel.Error);
			Assert.Equal((MessageCode.CouldNotWrite, Path.GetFullPath(_mods.PathOf(file + ".back"))), (refusal.Code, refusal.Message.Args.Single()));
		}

		FileSet.AssertEqual(before, FilesOfA());
		Assert.Equal((2, 2), (Edits("b/mod.ini"), Edits("c/mod.ini")));
	}

	[Fact]
	public void A_refresh_leaves_a_mod_alone_when_a_folder_with_an_old_backup_is_closed()
	{
		_mods.Write("a/buffers/body.buf", "old");
		new StepRun(_mods).ThenAll(StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("a/buffers/body.buf"), "new")).Commit();
		var before = FilesOfA();

		using (new ReadOnlyFolder(_mods.PathOf("a/buffers")))
			AssertLeftAlone(["a"], EditAll(Refresh));

		FileSet.AssertEqual(before, FilesOfA());
		Assert.Equal((2, 2), (Edits("b/mod.ini"), Edits("c/mod.ini")));
	}

	[Fact]
	public void A_run_that_changes_nothing_in_a_mod_does_not_name_its_list()
	{
		Directory.CreateDirectory(_mods.PathOf(List));

		AssertLeftAlone([], new StepRun(_mods).Then("b", StepActions.Edit).Commit(Refresh));

		Assert.Equal(1, Edits("b/mod.ini"));
	}

	[Fact]
	public void The_command_line_names_the_list_and_reports_a_failed_mod()
	{
		Directory.CreateDirectory(_mods.PathOf(List));

		var run = _mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.Contains("its changes cannot be listed for a restore", run.Output);
		Assert.Contains("zzmi-hub-backups.txt", run.Output);
		Assert.True(_mods.IsUpdated("b/mod.ini"));
	}

	private PipelineResult EditAll(CommitOptions? options = null) => new StepRun(_mods).ThenAll(StepActions.Edit).Commit(options);

	private int Edits(string ini) => _mods.Read(ini).Split(StepActions.EditMark).Length - 1;

	private FileSet FilesOfA() => _mods.Files().Without(file => !file.StartsWith("a/", StringComparison.Ordinal));

	private static void AssertLeftAlone(string[] folders, PipelineResult result)
	{
		var failed = result.Mods.Where(mod => mod.Report.Entries.Any(entry => entry.Level == ReportLevel.Error)).ToList();

		Assert.Equal(folders, failed.Select(mod => Path.GetFileName(mod.Directory)));
		Assert.All(failed.Take(1), mod => Assert.Contains(mod.Report.Entries, entry => entry.Code == MessageCode.ModNotListed));
	}
}
