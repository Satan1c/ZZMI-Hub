using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class BackupListTests : IDisposable
{
	private const string Mod = "a/mod.ini";
	private const string Created = "a/created.buf";
	private const string List = "a/zzmi-hub-backups.txt";
	private const string AnotherInstallation = "0123456789abcdef0123456789abcdef";

	private readonly OutdatedMods _mods = new(Mod);

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void A_list_exists_from_the_first_change_until_the_restore()
	{
		_mods.Run("hash", "--no-backup");
		Assert.DoesNotContain(List, _mods.Files().Keys);

		new StepRun(_mods).Then("a", StepActions.Edit).Commit();
		Assert.Contains(List, _mods.Files().Keys);

		Restore();
		Assert.Equal([Mod], _mods.Files().Keys);
	}

	[Theory]
	[InlineData("")]
	[InlineData("- ")]
	[InlineData("3 ")]
	[InlineData("-1 0 ")]
	[InlineData("3 9999999999999999999 ")]
	[InlineData("3 9223372036854775807 ")]
	public void An_entry_without_a_length_and_a_time_is_not_followed(string stamp)
	{
		Create();
		_mods.Write(List, $"created {Installation()} {stamp}created.buf\nend\n");

		Assert.Equal(1, Restore().ExitCode);

		Assert.Equal("new", _mods.Read(Created));
	}

	[Theory]
	[InlineData("")]
	[InlineData("created")]
	[InlineData("backup  \ncreated 3 1 \n\0\uFFFD\n")]
	[InlineData("changed mod.ini\n")]
	[InlineData("changed mod.ini\nmoved created.buf\nend\n")]
	public void A_mod_with_a_damaged_list_is_named_and_stays_as_it_is(string text)
	{
		_mods.Run("hash");
		Create();
		_mods.Write(List, text);
		var before = _mods.Files();

		var run = Restore();

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("zzmi-hub-backups.txt is damaged", run.Output);
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_list_that_was_cut_off_deletes_no_file()
	{
		_mods.Run("hash");
		Create();
		var lines = File.ReadAllLines(_mods.PathOf(List));
		File.WriteAllLines(_mods.PathOf(List), lines.SkipLast(1));

		Assert.Equal(1, Restore().ExitCode);

		Assert.Equal("new", _mods.Read(Created));
	}

	[Fact]
	public void A_file_that_a_list_names_without_its_original_counts_as_changed()
	{
		_mods.Write(List, "changed mod.ini\nend\n");

		var run = Restore();

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("mod.ini.back is missing", run.Output);
	}

	[Fact]
	public void A_run_reports_a_damaged_list_and_keeps_what_can_be_read()
	{
		_mods.Run("hash");
		Create();
		File.AppendAllText(_mods.PathOf(List), "damaged\n");

		var result = new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf("a/second.buf"), "new")).Commit();
		Restore();

		Assert.Contains(result.Mods.SelectMany(mod => mod.Report.Entries), entry => entry is { Level: ReportLevel.Warning, Code: MessageCode.BackupListDamaged });
		Assert.Equal([Created, Mod], _mods.Files().Keys);
		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));
	}

	[Fact]
	public void A_restore_changes_nothing_when_the_list_cannot_be_read()
	{
		_mods.Run("hash");
		Create();
		var before = _mods.Files();

		using (new LockedFile(_mods.PathOf(List)))
			Assert.Equal(1, Restore().ExitCode);

		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void Another_installation_puts_back_changed_files_and_leaves_created_ones()
	{
		_mods.Write("a/notes.txt.back", "the author's");
		_mods.Run("hash");
		Create();

		var run = new HubProcess().Run("restore", _mods.Folder);

		Assert.Equal(0, run.ExitCode);
		Assert.Equal((OutdatedMods.Ini, "new"), (_mods.Read(Mod), _mods.Read(Created)));
		Assert.DoesNotContain("changed ", _mods.Read(List), StringComparison.Ordinal);

		Restore();
		Assert.Equal([Mod, "a/notes.txt.back"], _mods.Files().Keys);
	}

	[Fact]
	public void A_file_whose_name_only_unix_allows_is_restored()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no such names.");
		const string Name = "a/50% a:b\\c\nd.buf";
		_mods.Write(Name, "old");
		var before = _mods.Files();

		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(Name), "new")).Commit();
		Assert.Equal("new", _mods.Read(Name));

		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_file_that_another_installation_created_is_backed_up()
	{
		var ini = new FileInfo(_mods.PathOf(Mod));
		_mods.Write(List, $"created {AnotherInstallation} {ini.Length} {ini.LastWriteTimeUtc.Ticks} mod.ini\nend\n");

		_mods.Run("hash");
		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod + ".back"));

		Restore();
		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));
	}

	[Fact]
	public void Lists_that_cannot_be_written_are_reported_once_and_stop_no_other()
	{
		_mods.Write("b/mod.ini", OutdatedMods.Ini);
		_mods.Write("c/mod.ini", OutdatedMods.Ini);
		Directory.CreateDirectory(_mods.PathOf(List));
		Directory.CreateDirectory(_mods.PathOf("b/zzmi-hub-backups.txt"));

		var result = new StepRun(_mods).ThenAll(mod => StepActions.Write(Path.Combine(mod.Directory, "created.buf"), "new")(mod)).Commit();

		var entries = result.Mods.SelectMany(mod => mod.Report.Entries);
		Assert.Single(entries, entry => entry is { Level: ReportLevel.Warning, Code: MessageCode.CouldNotWrite });
		Assert.True(File.Exists(_mods.PathOf("c/zzmi-hub-backups.txt")));
		Assert.Equal("new", _mods.Read(Created));
	}

	[Theory]
	[InlineData("../kept.txt")]
	[InlineData("..\\kept.txt")]
	[InlineData("sub/kept.txt")]
	[InlineData("sub\\kept.txt")]
	[InlineData("C:kept.txt")]
	[InlineData("..")]
	[InlineData("%2E%2E")]
	[InlineData("..%2Fkept.txt")]
	public void A_list_reaches_only_its_own_folder(string entry)
	{
		_mods.Write("kept.txt", "kept");
		_mods.Write("a/sub/kept.txt", "kept");

		AssertRejected(entry);

		Assert.Equal("kept", _mods.Read("kept.txt"));
		Assert.Equal("kept", _mods.Read("a/sub/kept.txt"));
	}

	[Fact]
	public void A_list_with_a_full_path_is_not_followed()
	{
		_mods.Write("kept.txt", "kept");

		AssertRejected(_mods.PathOf("kept.txt"));

		Assert.Equal("kept", _mods.Read("kept.txt"));
	}

	[Theory]
	[InlineData("mod.ini.back.1")]
	[InlineData("mod.ini.before-restore")]
	[InlineData("mod.ini.before-restore.1")]
	public void A_list_that_names_kept_content_does_not_remove_it(string entry)
	{
		_mods.Write($"a/{entry}", "kept");

		AssertRejected(entry);

		Assert.Equal("kept", _mods.Read($"a/{entry}"));
	}

	[Fact]
	public void A_list_that_links_to_another_file_is_not_written_through()
	{
		_mods.Write("kept.txt", "kept");
		Link.ToFile(_mods.PathOf(List), _mods.PathOf("kept.txt"));

		Create();
		Restore();

		Assert.Equal([Mod, "kept.txt"], _mods.Files().Keys);
		Assert.Equal("kept", _mods.Read("kept.txt"));
	}

	[Fact]
	public async Task A_restore_notes_backed_up_files_as_changed_before_it_moves_a_file()
	{
		var files = Enumerable.Range(0, 500).Select(number => _mods.PathOf($"a/created{number}.buf")).ToList();
		new StepRun(_mods).Then("a", mod => files.ForEach(file => StepActions.Write(file, "new")(mod))).Commit();
		files.ForEach(file => File.Copy(file, file + ".back"));
		Assert.Contains("created ", _mods.Read(List), StringComparison.Ordinal);

		var restore = Task.Run(Restore, TestContext.Current.CancellationToken);
		SpinWait.SpinUntil(() => restore.IsCompleted || files.Any(file => !File.Exists(file + ".back")));

		Assert.True(restore.IsCompleted || !_mods.Read(List).Contains("created ", StringComparison.Ordinal));
		Assert.Equal(0, (await restore).ExitCode);
		Assert.All(files, file => Assert.True(File.Exists(file)));
	}

	private RunOutcome Restore() => HubProgram.Run("restore", _mods.Folder);

	private void Create() => new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(Created), "new")).Commit();

	private string Installation() => _mods.Read(List).Split(' ')[1];

	private void AssertRejected(string entry)
	{
		Create();
		_mods.Write(List, $"changed {entry}\ncreated {Installation()} 4 1 {entry}\n{_mods.Read(List)}");

		var run = Restore();

		Assert.Contains(entry, run.Output + run.Errors);
		Assert.DoesNotContain(Created, _mods.Files().Keys);
	}
}
