using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
[Collection(OwnHome.Collection)]
public sealed class InstallationTests : IDisposable
{
	private const int Programs = 8;
	private const int Rounds = 10;
	private const string CreatesFile = "Texcoord/a-buffer-a-disabled-ini-names-is-copied";

	private readonly TempFolder _folder = new();

	private string Home => Path.Combine(_folder.Path, "home");

	public void Dispose() => _folder.Dispose();

	[Fact]
	public async Task Programs_that_start_together_for_the_first_time_share_one_installation()
	{
		for (var round = 0; round < Rounds; round++)
			Assert.Single((await InstallationsOfFirstRuns()).Distinct());
	}

	[Fact]
	public void When_the_id_cannot_be_stored_a_fix_warns_and_no_content_is_lost()
	{
		File.WriteAllText(Home, "a file where the app's folder belongs");
		using var mod = new InstalledMod(ModCase.Load(CreatesFile));
		var before = mod.Everything();

		var run = mod.RunIn(new HubProcess { Home = Home });
		new HubProcess { Home = Home }.Run("restore", mod.PathOf("."));

		Assert.Contains(RunReport.Read(run.Output), message => message.Code == MessageCode.CouldNotWrite);
		Assert.Empty(before.ChangedFrom(mod.Everything()));
	}

	private static async Task<string[]> InstallationsOfFirstRuns()
	{
		using var home = new OwnHome();
		using var mods = new OutdatedMods([.. Enumerable.Range(0, Programs).Select(program => $"{program}/mod.ini")]);
		using var start = new Barrier(Programs);

		await Task.WhenAll(Enumerable.Range(0, Programs).Select(program => OnOwnThread(() =>
		{
			start.SignalAndWait();
			new BackupStore().Save(mods.PathOf($"{program}/created.buf"), staged: mods.PathOf($"{program}/mod.ini"));
		})));

		return [.. Enumerable.Range(0, Programs).Select(program => File.ReadAllText(mods.PathOf($"{program}/zzmi-hub-backups.txt")).Split(' ')[1])];
	}

	private static Task OnOwnThread(Action action) =>
		Task.Factory.StartNew(action, TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
}
