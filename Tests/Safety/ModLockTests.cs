using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
[Collection(OwnHome.Collection)]
public sealed class ModLockTests : IDisposable
{
	private const int Rounds = 6;
	private const int ManyMods = 60;
	private const string Mod = "mod.ini";

	private readonly OwnHome _home = new();
	private readonly OutdatedMods _mods = new(Mod);

	public void Dispose()
	{
		_mods.Dispose();
		_home.Dispose();
	}

	[Fact]
	public async Task Two_programs_at_once_lose_no_original()
	{
		for (var round = 0; round < Rounds; round++)
		{
			using var mods = new OutdatedMods([.. Enumerable.Range(0, ManyMods).Select(mod => $"{mod}/{Mod}")]);
			var before = mods.Files();

			var runs = await Task.WhenAll(RefreshInOwnProcess(mods), RefreshInOwnProcess(mods));
			Restore(mods);

			Assert.All(runs, run => Assert.True(run.ExitCode == 0 || WasRefused(run), run.Output + run.Errors));
			FileSet.AssertEqual(before, mods.Files());
		}
	}

	[Theory]
	[InlineData("hash")]
	[InlineData("restore")]
	public void While_another_program_changes_mods_nothing_is_changed(string command)
	{
		_mods.Run("hash");
		_mods.Write("New/mod.ini", OutdatedMods.Ini);
		var before = _mods.Files();

		RunOutcome run;
		using (HoldAsAnotherProgram())
			run = InOwnProcess(_mods, command);

		Assert.Equal(1, run.ExitCode);
		Assert.True(WasRefused(run), run.Output + run.Errors);
		FileSet.AssertEqual(before, _mods.Files());
		Assert.Equal(0, InOwnProcess(_mods, command).ExitCode);
	}

	[Theory]
	[InlineData("hash", "--dry-run")]
	[InlineData("analyze")]
	public void While_another_program_changes_mods_they_can_be_looked_at(string command, params string[] options)
	{
		using var held = HoldAsAnotherProgram();

		Assert.Equal(0, _mods.Run(command, options).ExitCode);
	}

	[Fact]
	public async Task The_desktop_app_says_that_another_program_changes_mods()
	{
		using var hub = new Hub("hash");
		var ini = hub.AddMod("Vega");
		var original = File.ReadAllText(ini);
		await hub.Choose(hub.Mods);

		using var held = HoldAsAnotherProgram();
		await hub.Model.RunCommand.ExecuteAsync(null);
		var statusOfRun = hub.Model.Status;
		await hub.Model.RestoreCommand.ExecuteAsync(null);

		var refusal = Wording.Of(MessageCode.ModsBeingChanged);
		Assert.Equal((refusal, refusal), (statusOfRun, hub.Model.Status));
		Assert.Equal(original, File.ReadAllText(ini));
	}

	[Fact]
	public void Runs_of_one_program_do_not_wait_for_each_other()
	{
		using (ModLock.Take())
		{
			_mods.Run("hash");
			Assert.True(_mods.IsUpdated(Mod));
			Assert.Throws<IOException>(HoldAsAnotherProgram);
		}

		HoldAsAnotherProgram().Dispose();
	}

	[Fact]
	public void A_lock_that_cannot_be_used_is_only_a_warning()
	{
		Directory.CreateDirectory(AppFolders.ModLock);
		var warning = Language.English.Sentence(Message.Of(MessageCode.ModLockUnusable, AppFolders.ModLock)).TrimEnd('.');

		var run = _mods.Run("hash");
		Assert.True(_mods.IsUpdated(Mod));
		var restore = HubProgram.Run("restore", _mods.Folder);

		Assert.Equal(OutdatedMods.Ini, _mods.Read(Mod));
		Assert.Contains(warning, run.Output);
		Assert.Contains(warning, restore.Output);
	}

	private static FileStream HoldAsAnotherProgram() => new(AppFolders.ModLock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

	private static bool WasRefused(RunOutcome run) =>
		(run.Output + run.Errors).Contains(Language.English.Sentence(Message.Of(MessageCode.ModsBeingChanged)), StringComparison.Ordinal);

	private Task<RunOutcome> RefreshInOwnProcess(OutdatedMods mods) =>
		Task.Run(() => InOwnProcess(mods, "hash", "--refresh-backups"), TestContext.Current.CancellationToken);

	private RunOutcome InOwnProcess(OutdatedMods mods, string command, params string[] options) =>
		new HubProcess { Home = _home.Path }.Run([command, mods.Folder, .. command == "restore" ? [] : (string[])["--data", mods.Data], .. options]);

	private static void Restore(OutdatedMods mods) => HubProgram.Run("restore", mods.Folder);
}
