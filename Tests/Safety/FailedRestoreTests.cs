using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class FailedRestoreTests : IDisposable
{
	private const string List = "a/zzmi-hub-backups.txt";

	private readonly OutdatedMods _mods = new("a/mod.ini", "b/mod.ini");
	private readonly FileSet _original;

	public FailedRestoreTests()
	{
		_mods.Write("a/body.buf", "old");
		_original = _mods.Files();
	}

	public void Dispose() => _mods.Dispose();

	[Theory]
	[InlineData("a/mod.ini")]
	[InlineData("a/body.buf.back")]
	[InlineData("a/created.buf")]
	[InlineData("a/mod.ini", true)]
	public void A_mod_with_a_locked_file_is_named_and_stays_as_it_is(string locked, bool readOnly = false)
	{
		Change();
		if (readOnly)
			File.SetAttributes(_mods.PathOf(locked), FileAttributes.ReadOnly);

		var changed = _mods.Files();

		using (StuckFile.Locked(_mods.PathOf(locked)))
			AssertNames("a/" + Path.GetFileName(locked).Replace(".back", ""), Restore());

		FileSet.AssertEqual(changed.Without(IsInB), _mods.Files().Without(IsInB));
		Assert.Equal(OutdatedMods.Ini, _mods.Read("b/mod.ini"));
		AssertComesBack();
	}

	[Fact]
	public void When_a_file_fails_unexpectedly_the_rest_is_restored_and_another_try_completes_it()
	{
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "Only macOS has a lock that a restore does not notice before.");
		Change();

		using (StuckFile.Unnoticed(_mods.PathOf("a/body.buf")))
			AssertNames("a/body.buf: ", Restore());

		Assert.Equal(("new", "new"), (_mods.Read("a/body.buf"), _mods.Read("a/created.buf")));
		Assert.Equal((OutdatedMods.Ini, OutdatedMods.Ini), (_mods.Read("a/mod.ini"), _mods.Read("b/mod.ini")));
		AssertComesBack();
	}

	[Fact]
	public void A_list_that_cannot_be_deleted_is_named_and_the_files_come_back()
	{
		Change();

		using (StuckFile.Locked(_mods.PathOf(List)))
			AssertNames(List, Restore());

		FileSet.AssertEqual(_original, _mods.Files().Without(file => file == List));
		AssertComesBack();
	}

	[Theory]
	[InlineData("a/body.buf")]
	[InlineData("shared/body.buf")]
	public void A_file_whose_place_a_folder_has_taken_is_named_and_its_mod_comes_back_once_the_folder_is_gone(string buffer)
	{
		_mods.Write(buffer, "old");
		_mods.Write("a/mod.ini", OutdatedMods.Ini + $"[ResourceBody]\nfilename = ../{buffer}\n");
		var original = _mods.Files();
		Change(buffer);

		File.Delete(_mods.PathOf(buffer));
		Directory.CreateDirectory(_mods.PathOf(buffer));
		var changed = _mods.Files();

		AssertNames(buffer, Restore());

		FileSet.AssertEqual(changed.Without(IsInB), _mods.Files().Without(IsInB));
		Assert.Equal(OutdatedMods.Ini, _mods.Read("b/mod.ini"));

		Directory.Delete(_mods.PathOf(buffer));
		AssertComesBack(original);
	}

	[Theory]
	[InlineData("a/body.buf")]
	[InlineData("a/body.buf", true)]
	[InlineData("shared/body.buf")]
	public void A_file_whose_backup_is_missing_is_named_and_its_mod_comes_back_once_the_backup_is_there(string buffer, bool isFolder = false)
	{
		_mods.Write(buffer, "old");
		_mods.Write("a/mod.ini", OutdatedMods.Ini + $"[ResourceBody]\nfilename = ../{buffer}\n");
		var original = _mods.Files();
		Change(buffer);

		var backup = _mods.PathOf(buffer + ".back");
		File.Delete(backup);
		if (isFolder)
			Directory.CreateDirectory(backup);
		var changed = _mods.Files();

		AssertNames(buffer, Restore());
		AssertNames(buffer, Restore());

		FileSet.AssertEqual(changed.Without(IsInB), _mods.Files().Without(IsInB));
		Assert.Equal(OutdatedMods.Ini, _mods.Read("b/mod.ini"));

		if (isFolder)
			Directory.Delete(backup);
		File.WriteAllText(backup, "old");
		AssertComesBack(original);
	}

	private void Change(string buffer = "a/body.buf") =>
		new StepRun(_mods)
			.ThenAll(StepActions.Edit)
			.Then("a", StepActions.Write(_mods.PathOf(buffer), "new"))
			.Then("a", StepActions.Write(_mods.PathOf("a/created.buf"), "new"))
			.Commit();

	private RunOutcome Restore() => HubProgram.Run("restore", _mods.Folder);

	private void AssertComesBack(FileSet? original = null)
	{
		Assert.Equal(0, Restore().ExitCode);
		FileSet.AssertEqual(original ?? _original, _mods.Files());
	}

	private static void AssertNames(string file, RunOutcome run)
	{
		Assert.Equal(1, run.ExitCode);
		Assert.Contains(file, run.Output.Replace('\\', '/'));
	}

	private static bool IsInB(string file) => file.StartsWith("b/", StringComparison.Ordinal);
}
