using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class RefreshedBackupTests : IDisposable
{
	private const string Mod = "a/mod.ini";
	private const string OtherMod = "b/mod.ini";
	private const string List = "a/zzmi-hub-backups.txt";
	private const string NamesBody = OutdatedMods.Ini + "[ResourceBody]\nfilename = ../shared/body.buf\n";
	private static readonly CommitOptions Refresh = new() { RefreshBackups = true };

	private readonly OutdatedMods _mods = new(Mod, OtherMod);

	public void Dispose() => _mods.Dispose();

	[Theory]
	[InlineData("a/body.buf")]
	[InlineData("a/buffers/body.buf")]
	[InlineData("a/other.ini")]
	public void Backups_of_files_that_the_run_did_not_change_go(string unchanged)
	{
		_mods.Write(unchanged, "; old");
		Write(unchanged, "; new");
		Edit("a");
		var before = WithoutBackups();

		Edit("a", Refresh);
		Assert.Equal([Mod + ".back", List], Backups());

		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void Mods_without_changes_keep_their_backups()
	{
		Edit("a");
		Edit("b");
		var before = _mods.Read(Mod);

		Edit("a", Refresh);
		Restore();

		Assert.Equal((before, OutdatedMods.Ini), (_mods.Read(Mod), _mods.Read(OtherMod)));
	}

	[Fact]
	public void Mods_that_share_a_file_are_refreshed_together()
	{
		_mods.Write("shared/body.buf", "old");
		_mods.Write(Mod, NamesBody);
		_mods.Write(OtherMod, NamesBody);
		Write("shared/body.buf", "new");
		Edit("b");
		var before = WithoutBackups();

		Edit("a", Refresh);
		Restore();

		FileSet.AssertEqual(before, _mods.Files());
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Files_that_earlier_runs_created_become_part_of_the_mod(bool changesThem)
	{
		Write("a/created.buf", "first");
		Assert.Contains("created ", _mods.Read(List), StringComparison.Ordinal);
		var before = WithoutBackups();

		Edit("a", Refresh);
		if (changesThem)
			Write("a/created.buf", "second");

		Assert.DoesNotContain("created ", _mods.Read(List), StringComparison.Ordinal);
		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public async Task A_refresh_notes_a_file_as_its_own_original_before_its_backup_goes()
	{
		var files = Enumerable.Range(0, 500).Select(number => _mods.PathOf($"a/body{number}.buf")).ToList();
		files.ForEach(file => File.WriteAllText(file, "old"));
		new StepRun(_mods).Then("a", mod => files.ForEach(file => StepActions.Write(file, "changed")(mod))).Commit();

		var refresh = Task.Run(() => Edit("a", Refresh), TestContext.Current.CancellationToken);
		while (!refresh.IsCompleted && File.Exists(files[0] + ".back"))
			Thread.SpinWait(1);
		var entries = File.ReadAllLines(_mods.PathOf(List)).Where(line => line.EndsWith(" body0.buf", StringComparison.Ordinal)).ToList();

		await refresh;
		Assert.False(File.Exists(files[0] + ".back"));
		Assert.All(entries, entry => Assert.StartsWith($"changed {"changed".Length} ", entry, StringComparison.Ordinal));
	}

	[Fact]
	public void Backups_that_no_run_used_stay()
	{
		_mods.Write("a/notes.txt.back", "the author's");

		Edit("a", Refresh);
		Restore();

		Assert.Equal("the author's", _mods.Read("a/notes.txt.back"));
		Assert.DoesNotContain("a/notes.txt", _mods.Files().Keys);
	}

	[Fact]
	public void Files_that_the_run_itself_creates_are_removed_by_a_restore()
	{
		_mods.Write("a/created.buf.back", "of a file that is gone");

		Write("a/created.buf", "new", Refresh);
		Restore();

		Assert.Equal([Mod, OtherMod], _mods.Files().Keys);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_run_that_writes_nothing_leaves_all_backups(bool dryRun)
	{
		Edit("a");
		var before = _mods.Files();

		new StepRun(_mods).ThenAll(mod =>
		{
			if (dryRun)
				StepActions.Edit(mod);
		}).Commit(Refresh with { DryRun = dryRun });

		FileSet.AssertEqual(before, _mods.Files());
	}

	private void Edit(string folder, CommitOptions? options = null) =>
		new StepRun(_mods).Then(folder, mod =>
		{
			if (Path.GetFileName(mod.IniPath) == "mod.ini")
				StepActions.Edit(mod);
		}).Commit(options);

	private void Write(string file, string text, CommitOptions? options = null) =>
		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(file), text)).Commit(options);

	private FileSet WithoutBackups() => _mods.Files().Without(IsBackup);

	private IEnumerable<string> Backups() => _mods.Files().Keys.Where(IsBackup);

	private static bool IsBackup(string path) => path.EndsWith(".back", StringComparison.Ordinal) || path.EndsWith("zzmi-hub-backups.txt", StringComparison.Ordinal);

	private void Restore() => HubProgram.Run("restore", _mods.Folder);
}
