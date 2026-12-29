using System.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Updates;

[Trait("Area", "Gui")]
public sealed class UpdateInstallTests : IDisposable
{
	private readonly InstalledApp _app = new();
	private readonly Hub _hub = new("hash");

	public void Dispose()
	{
		_hub.Dispose();
		_app.Dispose();
	}

	private FakeRestartHost ShowingItsWindow() => new() { OnStart = update => StartedProgram.Confirm(_app.Files, update) };

	private async Task<AppUpdateViewModel> OfferWithWorkDuringTheDownload(FakeRestartHost host)
	{
		var model = await _app.Offer(host);
		_app.GitHub.BeforeAnswer = () =>
		{
			model.IsLocked = true;

			return Task.CompletedTask;
		};

		return model;
	}

	private static Task Waits(AppUpdateViewModel model)
	{
		var waits = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		model.PropertyChanged += (_, _) =>
		{
			if (model.Note == Wording.Of(MessageCode.UpdateWaits))
				waits.TrySetResult();
		};

		return waits.Task;
	}

	[Fact]
	public async Task The_app_quits_once_the_new_version_shows_its_window()
	{
		var host = ShowingItsWindow();
		var model = await _app.Offer(host);

		await model.UpdateCommand.ExecuteAsync(null);

		Assert.Equal(["save", "start", "hide", "quit"], host.Calls);
		Assert.Equal(InstalledApp.New, _app.Program);
	}

	[Fact]
	public async Task A_new_version_that_is_slow_to_start_is_kept()
	{
		var host = new FakeRestartHost();
		var model = await _app.Offer(host);

		await model.UpdateCommand.ExecuteAsync(null);

		Assert.Equal("quit", host.Calls[^1]);
		Assert.Equal(InstalledApp.New, _app.Program);
	}

	[Fact]
	public async Task A_new_version_that_ends_before_its_window_is_undone()
	{
		var host = new FakeRestartHost { HasEnded = () => true };
		var model = await _app.Offer(host);

		await model.UpdateCommand.ExecuteAsync(null);

		Assert.Equal(["save", "start", "hide", "show"], host.Calls);
		Assert.True(_app.IsUntouched);
		Assert.Contains(InstalledApp.NewVersion, model.Note);
	}

	[Fact]
	public async Task A_new_version_that_cannot_be_started_is_undone()
	{
		var host = new FakeRestartHost(new Win32Exception("not a program"));
		var model = await _app.Offer(host);

		await model.UpdateCommand.ExecuteAsync(null);

		Assert.DoesNotContain("quit", host.Calls);
		Assert.True(_app.IsUntouched);
		Assert.Contains("not a program", model.Note);
	}

	[Fact]
	public async Task A_refused_download_changes_nothing_and_says_why()
	{
		var host = new FakeRestartHost();
		var model = await _app.Offer(host);
		_app.GitHub.Serve(InstalledApp.AssetUrl, [1, 2, 3]);

		await model.UpdateCommand.ExecuteAsync(null);

		Assert.Empty(host.Calls);
		Assert.True(_app.IsUntouched);
		Assert.Contains("checksum", model.Note);
	}

	[Fact]
	public async Task A_cancelled_download_changes_nothing_and_can_be_repeated()
	{
		var host = ShowingItsWindow();
		var model = await _app.Offer(host);
		_app.GitHub.BeforeAnswer = () =>
		{
			model.CancelCommand.Execute(null);

			return Task.CompletedTask;
		};

		await model.UpdateCommand.ExecuteAsync(null);

		Assert.Empty(host.Calls);
		Assert.True(_app.IsUntouched);
		Assert.Equal(Wording.Of(MessageCode.Cancelled), model.Note);
		Assert.True(model.UpdateCommand.CanExecute(null));
	}

	[Fact]
	public async Task A_check_blocks_the_update_that_it_may_change()
	{
		var model = await _app.Offer(ShowingItsWindow());
		var release = new TaskCompletionSource();
		_app.GitHub.BeforeAnswer = () => release.Task;

		var check = model.CheckCommand.ExecuteAsync(null);
		Assert.False(model.UpdateCommand.CanExecute(null));

		release.SetResult();
		await check;
		Assert.True(model.UpdateCommand.CanExecute(null));
	}

	[Fact]
	public async Task Work_that_the_end_of_the_app_would_cut_off_blocks_the_update()
	{
		using var look = new Look();
		var update = await _app.Offer(ShowingItsWindow());
		var hub = new MainViewModel(_hub.Picker, HubApi.Tools()) { Appearance = look.Model, AppUpdate = update };
		var button = new CommandButton(update.UpdateCommand);
		var release = new TaskCompletionSource();
		look.Web.BeforeAnswer = () => release.Task;

		var theme = look.Model.Start(InstalledApp.NewVersion);
		Assert.False(button.IsEnabled);
		release.SetResult();
		await theme;
		Assert.True(button.IsEnabled);

		_hub.Picker.Folders.Enqueue(_hub.Mods);
		button.Changes.Clear();
		await hub.Data.GenerateFromLocalCommand.ExecuteAsync(null);
		Assert.Equal([false, true], button.Changes);

		button.Changes.Clear();
		await hub.Data.Cache.DeleteCommand.ExecuteAsync(null);
		Assert.Equal([false, true], button.Changes);
	}

	[Fact]
	public async Task Work_that_begins_during_the_download_ends_before_the_app_does()
	{
		var host = ShowingItsWindow();
		var model = await OfferWithWorkDuringTheDownload(host);
		var waits = Waits(model);

		var update = model.UpdateCommand.ExecuteAsync(null);
		await waits;
		Assert.Empty(host.Calls);

		model.IsLocked = false;
		await update;
		Assert.Equal(["save", "start", "hide", "quit"], host.Calls);
		Assert.Equal("", model.Note);
	}

	[Fact]
	public async Task An_update_that_waits_for_other_work_can_be_cancelled()
	{
		var host = ShowingItsWindow();
		var model = await OfferWithWorkDuringTheDownload(host);
		var waits = Waits(model);

		var update = model.UpdateCommand.ExecuteAsync(null);
		await waits;
		model.CancelCommand.Execute(null);
		await update;

		Assert.Empty(host.Calls);
		Assert.Equal((InstalledApp.Old, Wording.Of(MessageCode.Cancelled)), (_app.Program, model.Note));

		_app.GitHub.BeforeAnswer = () => Task.CompletedTask;
		model.IsLocked = false;
		await model.UpdateCommand.ExecuteAsync(null);
		Assert.Equal((InstalledApp.New, ""), (_app.Program, model.Note));
	}

	[Fact]
	public async Task Runs_and_updates_exclude_each_other()
	{
		var update = await _app.Offer(ShowingItsWindow());
		var hub = new MainViewModel(_hub.Picker, HubApi.Tools(), _hub.Model.Remember()) { PathSettleDelay = TimeSpan.Zero, AppUpdate = update };
		_hub.AddMod("Vega");
		hub.Path = _hub.Mods;
		await hub.ResourcesRefresh;
		var buttons = new[] { hub.RunCommand, hub.AnalyzeCommand, hub.RestoreCommand, hub.RestartNowCommand }.Select(command => new CommandButton(command)).ToList();
		var updateButton = new CommandButton(update.UpdateCommand);

		await hub.RunCommand.ExecuteAsync(null);
		Assert.Equal([false, true], updateButton.Changes);

		var release = new TaskCompletionSource();
		_app.GitHub.BeforeAnswer = () => release.Task;
		var installing = update.UpdateCommand.ExecuteAsync(null);
		Assert.All(buttons, button => Assert.False(button.IsEnabled));
		release.SetResult();
		await installing;
		Assert.All(buttons, button => Assert.True(button.IsEnabled));
	}
}
