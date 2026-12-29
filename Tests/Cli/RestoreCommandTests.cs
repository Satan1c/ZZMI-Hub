using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class RestoreCommandTests
{
	[Fact]
	public void Restored_files_are_listed()
	{
		using var mods = new OutdatedMods("One/mod.ini", "Two/mod.ini", "Three/mod.ini");
		mods.Run("hash", "--mod", "One/mod.ini", "--mod", "Two/mod.ini");

		var run = HubProgram.Run("restore", mods.Folder);

		var output = run.Output.Replace('\\', '/');
		Assert.Equal(0, run.ExitCode);
		Assert.Contains("One/mod.ini", output);
		Assert.Contains("Two/mod.ini", output);
		Assert.DoesNotContain("Three/mod.ini", output);
	}

	[Fact]
	public void Removed_files_are_told_from_restored_ones()
	{
		using var mods = new OutdatedMods("mod.ini");
		mods.Run("hash");
		new StepRun(mods).ThenAll(StepActions.Write(mods.PathOf("added.buf"), "added")).Commit();

		var output = HubProgram.Run("restore", mods.Folder).Output;

		Assert.Contains(Language.English.Sentence(Message.Of(MessageCode.FileRestored, "mod.ini")), output);
		Assert.Contains(Language.English.Sentence(Message.Of(MessageCode.FileRemoved, "added.buf")), output);
		Assert.Contains(Language.English.Sentence(Message.Of(MessageCode.FilesRestored, 1, mods.Folder)), output);
	}

	[Fact]
	public void Without_backups_there_is_nothing_to_do()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = HubProgram.Run("restore", mods.Folder);

		Assert.Equal(0, run.ExitCode);
		Assert.DoesNotContain("mod.ini", run.Output);
	}

	[Fact]
	public void Without_a_path_the_current_folder_is_restored()
	{
		using var mods = new OutdatedMods("mod.ini");
		mods.Run("hash");

		new HubProcess { Folder = mods.Folder }.Run("restore");

		Assert.Equal(OutdatedMods.Ini, mods.Read("mod.ini"));
	}

	[Fact]
	public void The_path_of_an_ini_restores_its_folder()
	{
		using var mods = new OutdatedMods("mod.ini");
		mods.Run("hash");

		var run = HubProgram.Run("restore", mods.PathOf("mod.ini"));

		Assert.Equal(0, run.ExitCode);
		Assert.Equal(OutdatedMods.Ini, mods.Read("mod.ini"));
	}

	[Fact]
	public void A_folder_that_is_not_there_fails()
	{
		using var mods = new OutdatedMods();

		Assert.Equal(1, HubProgram.Run("restore", mods.PathOf("missing")).ExitCode);
	}
}
