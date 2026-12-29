using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class LinkTests : IDisposable
{
	private const string Mod = "a/mod.ini";

	private readonly OutdatedMods _mods = new(Mod);
	private readonly TempFolder _outside = new();

	public void Dispose()
	{
		_mods.Dispose();
		_outside.Dispose();
	}

	[Fact]
	public void A_folder_with_several_names_is_restored_once()
	{
		_mods.Run("hash");
		LinkFolder("b", _mods.PathOf("a"));

		var run = Restore();

		Assert.Equal((0, OutdatedMods.Ini), (run.ExitCode, _mods.Read(Mod)));
		Assert.Empty(ToolRunner.Restore(_mods.Folder).Warnings());
		Assert.Equal(["mod.ini"], Directory.EnumerateFiles(_mods.PathOf("a")).Select(Path.GetFileName));
	}

	[Fact]
	public void A_linked_folder_outside_the_chosen_one_is_named_and_not_restored()
	{
		WriteOutside("mod.ini", "current");
		WriteOutside("mod.ini.back", "older");
		LinkFolder("linked", _outside.Path);

		var run = Restore();

		Assert.Equal(0, run.ExitCode);
		Assert.Contains("linked", run.Output);
		Assert.Equal(("current", "older"), (ReadOutside("mod.ini"), ReadOutside("mod.ini.back")));
	}

	[Fact]
	public void A_mod_in_a_linked_folder_that_a_fix_changed_is_restored_only_from_its_real_folder()
	{
		WriteOutside("mod.ini", OutdatedMods.Ini);
		LinkFolder("linked", _outside.Path);
		_mods.Run("hash");

		var run = Restore();

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("linked", run.Output);
		Assert.Contains(OutdatedMods.NewHash, ReadOutside("mod.ini"));
		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));

		Assert.Equal(0, HubProgram.Run("restore", _outside.Path).ExitCode);
		Assert.Equal(OutdatedMods.Ini, ReadOutside("mod.ini"));
		Assert.Equal(0, Restore().ExitCode);
	}

	[Theory]
	[InlineData("a/also.buf", "a/body.buf")]
	[InlineData("a/body.buf", "a/also.buf")]
	public void A_buffer_with_two_names_gets_its_original_back(string first, string second)
	{
		_mods.Write("a/body.buf", "original");
		LinkFile("a/also.buf", "body.buf");
		var before = _mods.Files();
		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(first), "first")).Commit();
		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(second), "second")).Commit();

		Restore();

		FileSet.AssertEqual(before, _mods.Files());
	}

	[Theory]
	[InlineData("a/body.buf", "a/body.buf.back")]
	[InlineData("a/body.buf.back", "a/body.buf")]
	public void A_restore_neither_reads_nor_writes_through_a_link_of_the_mod(string link, string file)
	{
		WriteOutside("private.txt", "private");
		LinkFile(link, Path.Combine(_outside.Path, "private.txt"));
		_mods.Write(file, "the mod's");

		Restore();

		Assert.Equal(("private", "the mod's"), (ReadOutside("private.txt"), _mods.Read(file)));
	}

	[Theory]
	[InlineData("a/body.buf")]
	[InlineData("shared/body.buf")]
	public void A_mod_with_a_link_that_has_a_backup_is_not_restored_in_part(string link)
	{
		WriteOutside("private.txt", "private");
		_mods.Write(link, "old");
		_mods.Write(Mod, OutdatedMods.Ini + $"[ResourceBody]\nfilename = ../{link}\n");
		_mods.Write("b/mod.ini", OutdatedMods.Ini);
		new StepRun(_mods).ThenAll(StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf(link), "new")).Commit();

		File.Delete(_mods.PathOf(link));
		LinkFile(link, Path.Combine(_outside.Path, "private.txt"));
		var run = Restore();

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(link.Replace('/', Path.DirectorySeparatorChar), run.Output);
		Assert.Contains(StepActions.EditMark, _mods.Read(Mod));
		Assert.Equal("old", _mods.Read(link + ".back"));
		Assert.Equal(OutdatedMods.Ini, _mods.Read("b/mod.ini"));
	}

	[Fact]
	public void A_link_in_the_place_of_a_backup_keeps_its_mod_as_it_is()
	{
		WriteOutside("private.txt", "private");
		LinkFile(Mod + ".back", Path.Combine(_outside.Path, "private.txt"));

		var run = _mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.Contains("mod.ini.back", run.Output);
		Assert.Equal((OutdatedMods.Ini, "private"), (_mods.Read(Mod), ReadOutside("private.txt")));
	}

	[Fact]
	public void A_link_that_leads_nowhere_keeps_only_its_mod_as_it_is()
	{
		LinkFile("a/new.buf", "missing.txt");
		_mods.Write("b/mod.ini", OutdatedMods.Ini);

		new StepRun(_mods).ThenAll(StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("a/new.buf"), "new")).Commit();

		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));
		Assert.Contains(StepActions.EditMark, _mods.Read("b/mod.ini"));
		Assert.False(File.Exists(_mods.PathOf("a/missing.txt")));
	}

	private RunOutcome Restore() => HubProgram.Run("restore", _mods.Folder);

	private void LinkFolder(string name, string target) => Link.ToFolder(_mods.PathOf(name), target);

	private void LinkFile(string name, string target) => Link.ToFile(_mods.PathOf(name), target);

	private void WriteOutside(string name, string text) => File.WriteAllText(Path.Combine(_outside.Path, name), text);

	private string ReadOutside(string name) => File.ReadAllText(Path.Combine(_outside.Path, name));
}
