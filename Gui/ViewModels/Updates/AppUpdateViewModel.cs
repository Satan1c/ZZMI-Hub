using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.Updates;

public sealed partial class AppUpdateViewModel : ObservableObject
{
	private const string AppName = "ZZMI-Hub";

	private UpdateOffer _offer;

	public AppReleases Releases { get; init; } = new(CheckedRelease.SharedClient);

	public RunningProgram Program { get; init; } = RunningProgram.Current;

	public string Repository { get; init; } = ReleaseAssets.DefaultRepository;

	public Action<string>? OpenAddress { get; set; }

	[ObservableProperty]
	public partial string Version { get; set; } = "dev";

	[ObservableProperty]
	public partial bool CheckAtStart { get; set; } = true;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(UpdateCommand))]
	public partial bool IsChecking { get; private set; }

	[ObservableProperty]
	public partial string CheckResult { get; private set; } = "";

	[ObservableProperty]
	public partial bool IsOffered { get; private set; }

	[ObservableProperty]
	public partial string OfferText { get; private set; } = "";

	[ObservableProperty]
	public partial string Note { get; private set; } = "";

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(UpdateCommand))]
	public partial bool CanInstall { get; private set; }

	public async Task Start()
	{
		if (Program.Files is { } files)
			await Task.Run(() => StartedProgram.Confirm(files, Program.Update));

		await Task.WhenAll(RemoveLeftovers(), CheckQuietly());
	}

	private Task RemoveLeftovers() =>
		Program.Files is { } files ? Task.Run(() => StartedProgram.RemoveLeftovers(files, Program.Update)) : Task.CompletedTask;

	private async Task CheckQuietly()
	{
		if (!CheckAtStart)
			return;

		try
		{
			await Find();
		}
		catch (Exception exception)
		{
			Trace.TraceWarning($"Could not check for updates: {exception.Message}");
		}
	}

	[RelayCommand(CanExecute = nameof(CanCheck))]
	private async Task Check()
	{
		CheckResult = "";

		try
		{
			await Find();
			CheckResult = IsOffered ? OfferText : Message.Of(MessageCode.UpdateUpToDate, $"{AppName} {Version}").Sentence();
		}
		catch (Exception exception)
		{
			CheckResult = Message.Of(MessageCode.LspLatestFailed).Because(Message.From(exception)).Sentence();
		}
	}

	private bool CanCheck() => !IsChecking && !IsInstalling;

	private async Task Find()
	{
		IsChecking = true;

		try
		{
			Offer(await Task.Run(() => Releases.Newer(Repository, Version, Program.Runtime)));
		}
		finally
		{
			IsChecking = false;
		}
	}

	private void Offer(UpdateOffer? found)
	{
		IsOffered = found is not null;
		if (found is not { } offer)
			return;

		_offer = offer;
		OfferText = Message.Of(MessageCode.LspUpdateAvailable, offer.Version).Sentence();

		var obstacle = Program.WhyNotReplaceable(offer);
		(CanInstall, Note) = (obstacle is null, obstacle?.Sentence() ?? "");
	}

	[RelayCommand]
	private void OpenPage()
	{
		if (OpenAddress is { } open && FolderReveal.Try(open, _offer.Page, "the browser") is { } failure)
			Note = failure;
	}

	[RelayCommand(CanExecute = nameof(CanPostpone))]
	private void Later() => IsOffered = false;

	private bool CanPostpone() => !IsInstalling;
}
