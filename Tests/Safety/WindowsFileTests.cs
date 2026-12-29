using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class WindowsFileTests : IDisposable
{
	private const string Mod = "a/mod.ini";
	private const string Other = "b/mod.ini";
	private const string Buffer = "a/body.buf";
	private const int ShortPathLimit = 260;

	private static readonly DateTime Created = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	private readonly OutdatedMods _mods;

	public WindowsFileTests()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has these rules for files.");
		_mods = new OutdatedMods(Mod, Other);
		File.SetCreationTimeUtc(_mods.PathOf(Mod), Created);
	}

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void A_run_names_an_ini_that_another_program_holds_and_leaves_it()
	{
		var run = WhileHeld(Mod, "hash", "--data", _mods.Data);

		Assert.Equal(2, run.ExitCode);
		Assert.Contains(Mod, Slashed(run.Output));
		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));
		Assert.Equal([Mod, Other, Other + ".back", "b/zzmi-hub-backups.txt"], _mods.Files().Keys);
		Assert.True(_mods.IsUpdated(Other));
	}

	[Fact]
	public void A_restore_names_an_ini_that_another_program_holds_and_leaves_its_mod()
	{
		_mods.Run("hash");

		var restore = WhileHeld(Mod, "restore");

		Assert.Equal(1, restore.ExitCode);
		Assert.Contains(Mod, Slashed(restore.Output));
		Assert.True(_mods.IsUpdated(Mod));
		Assert.Equal((OutdatedMods.Ini, OutdatedMods.Ini), (_mods.Read(Mod + ".back"), _mods.Read(Other)));
	}

	[Fact]
	public void A_backup_is_the_original_file_itself()
	{
		_mods.Run("hash");

		Assert.True(_mods.IsUpdated(Mod));
		AssertBackupIsTheOriginal();
	}

	[Fact]
	public void A_folder_typed_with_forward_slashes_gets_the_same_backups()
	{
		var typed = Slashed(_mods.Folder) + "/a/..";

		Assert.Equal(0, HubProgram.Run("hash", typed, "--data", _mods.Data).ExitCode);

		Assert.True(_mods.IsUpdated(Mod));
		AssertBackupIsTheOriginal();
	}

	[Theory]
	[InlineData("a/mod.ini")]
	[InlineData(@"a\..\a\mod.ini")]
	public void A_file_named_in_another_way_gets_the_same_backup(string name)
	{
		new BackupStore().Save(_mods.PathOf(name), staged: _mods.PathOf(Other));

		AssertBackupIsTheOriginal();
	}

	[Fact]
	public void A_mod_with_a_long_path_is_changed_and_restored()
	{
		var deep = string.Join('/', Enumerable.Repeat(new string('d', 60), 5)) + "/mod.ini";
		Assert.True(_mods.PathOf(deep).Length > ShortPathLimit);
		_mods.Write(deep, OutdatedMods.Ini);
		var before = _mods.Files();

		Assert.Equal(0, _mods.Run("hash").ExitCode);
		Assert.True(_mods.IsUpdated(deep));

		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_file_named_in_another_letter_case_has_one_backup()
	{
		_mods.Write(Buffer, "old");

		WriteBuffer(Buffer, "new");
		WriteBuffer("a/BODY.BUF", "newer");
		Assert.Equal(("newer", "old"), (_mods.Read(Buffer), _mods.Read(Buffer + ".back")));

		Restore();
		Assert.Equal("old", _mods.Read(Buffer));
		Assert.Equal([Buffer, Mod, Other], _mods.Files().Keys, StringComparer.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData("CON")]
	[InlineData("NUL")]
	[InlineData("Blend.buf.")]
	[InlineData("Blend.buf:stream")]
	public void A_mod_that_names_a_special_file_stops_no_run_and_can_be_restored(string name)
	{
		var ini = SampleMod.Write(_mods.PathOf("special"));
		File.WriteAllText(ini, File.ReadAllText(ini).Replace("Blend.buf", name));
		var before = _mods.Files();

		var run = InOwnProcess("fix", "--data", _mods.Data);

		Assert.True(run.ExitCode is 0 or 2, run.Output + run.Errors);
		Assert.True(_mods.IsUpdated(Other));

		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	private void AssertBackupIsTheOriginal()
	{
		Assert.Equal(Created, File.GetCreationTimeUtc(_mods.PathOf(Mod + ".back")));
		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod + ".back"));
	}

	private static string Slashed(string text) => text.Replace('\\', '/');

	private RunOutcome WhileHeld(string file, string command, params string[] options)
	{
		using var held = new LockedFile(_mods.PathOf(file));

		return InOwnProcess(command, options);
	}

	private RunOutcome InOwnProcess(string command, params string[] options) => new HubProcess().Run([command, _mods.Folder, .. options]);

	private void WriteBuffer(string file, string text) => new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(file), text)).Commit();

	private void Restore() => Assert.Equal(0, HubProgram.Run("restore", _mods.Folder).ExitCode);
}
