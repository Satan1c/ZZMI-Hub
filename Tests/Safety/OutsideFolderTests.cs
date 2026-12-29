using System.Diagnostics;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class OutsideFolderTests : IDisposable
{
	private readonly OutdatedMods _mods = new("a/mod.ini", "b/mod.ini");
	private readonly TempFolder _outside = new();
	private string? _junction;

	public void Dispose()
	{
		if (_junction is not null)
			Directory.Delete(_junction);

		_mods.Dispose();
		_outside.Dispose();
	}

	[Theory]
	[InlineData("../body.buf")]
	[InlineData("a/../../body.buf")]
	[InlineData("../Mods2/body.buf")]
	public void A_mod_that_would_change_a_file_outside_the_opened_folder_fails(string file)
	{
		var outside = Path.GetFullPath(_mods.PathOf(file));
		Directory.CreateDirectory(Path.GetDirectoryName(outside)!);
		File.WriteAllText(outside, "old");

		var result = new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(file), "new")).Then("b", StepActions.Edit).Commit();

		Assert.Equal("old", File.ReadAllText(outside));
		Assert.Contains(result.Mods[0].Report.Entries, entry => entry.Level == ReportLevel.Error);
		Assert.Contains(StepActions.EditMark, _mods.Read("b/mod.ini"));
	}

	[Fact]
	public void A_linked_ini_stays_as_it_is_and_is_named()
	{
		LinkOutside("a/mod.ini");
		var before = _mods.Files();

		var run = _mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.Contains("leads through a link", run.Output + run.Errors);
		Assert.Equal(OutdatedMods.Ini, File.ReadAllText(OutsidePath("mod.ini")));
		Assert.Contains(OutdatedMods.NewHash, _mods.Read("b/mod.ini"));

		Assert.Equal(0, HubProgram.Run("restore", _mods.Folder).ExitCode);
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void What_a_linked_ini_shares_stays_as_it_is_too()
	{
		const string UsesBody = "[ResourceBody]\nfilename = ../body.buf\n";
		_mods.Write("body.buf", "old");
		_mods.Write("a/mod.ini", UsesBody);
		_mods.Write("b/mod.ini", UsesBody);
		_mods.Write("c/mod.ini", OutdatedMods.Ini);
		LinkOutside("a/mod.ini");

		new StepRun(_mods).ThenAll(StepActions.Edit).Then("b", StepActions.Write(_mods.PathOf("body.buf"), "new")).Commit();

		Assert.Equal(("old", UsesBody), (_mods.Read("body.buf"), _mods.Read("b/mod.ini")));
		Assert.Contains(StepActions.EditMark, _mods.Read("c/mod.ini"));
	}

	[Fact]
	public void A_linked_ini_that_needs_no_change_is_not_reported()
	{
		LinkOutside("a/mod.ini");

		var result = new StepRun(_mods).Then("b", StepActions.Edit).Commit();

		Assert.DoesNotContain(result.Mods.SelectMany(mod => mod.Report.Entries), entry => entry.Level == ReportLevel.Error);
		Assert.Contains(StepActions.EditMark, _mods.Read("b/mod.ini"));
	}

	[Theory]
	[InlineData("a/body.buf", "a/body.buf")]
	[InlineData("a/parts", "a/parts/body.buf")]
	[InlineData("a/parts", "a/parts/new.buf")]
	public void A_mod_with_a_file_behind_a_link_stays_as_it_is(string link, string file)
	{
		_mods.Write("a/parts/body.buf", "old");
		_mods.Write("a/body.buf", "old");
		LinkOutside(link);
		var before = _mods.Files();

		var result = new StepRun(_mods).Then("a", StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf(file), "new")).Commit();

		Assert.Contains(result.Mods[0].Report.Entries, entry => entry.Level == ReportLevel.Error);
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void A_mod_in_a_linked_folder_is_changed_and_can_be_restored_there()
	{
		_mods.Write("a/body.buf", "old");
		var before = _mods.Files();
		LinkOutside("a");

		new StepRun(_mods).Then("a", StepActions.Edit).Then("a", StepActions.Write(_mods.PathOf("a/body.buf"), "new")).Commit();
		Assert.Equal("new", File.ReadAllText(OutsidePath("a/body.buf")));

		HubProgram.Run("restore", OutsidePath("a"));
		FileSet.AssertEqual(before, _mods.Files());
	}

	private void LinkOutside(string name)
	{
		var (path, target) = (_mods.PathOf(name), OutsidePath(Path.GetFileName(name)));
		var isFolder = Directory.Exists(path);

		Directory.Move(path, target);

		if (OperatingSystem.IsWindows() && isFolder)
			CreateJunction(path, target);
		else
			Link.ToFile(path, target);
	}

	private void CreateJunction(string path, string target)
	{
		// The full path has no slashes, which mklink would take for options.
		using var process = Process.Start("cmd", ["/c", "mklink", "/J", Path.GetFullPath(path), target]);
		process.WaitForExit();

		Assert.Equal(0, process.ExitCode);
		_junction = path;
	}

	private string OutsidePath(string name) => Path.Combine(_outside.Path, name);
}
