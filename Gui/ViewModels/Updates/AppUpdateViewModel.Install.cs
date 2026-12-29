using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.Updates;

public sealed partial class AppUpdateViewModel
{
	private static readonly TimeSpan WorkCheckInterval = TimeSpan.FromMilliseconds(100);

	private Action? _cancel;

	public IRestartHost? RestartHost { get; set; }

	public TimeSpan StartLimit { get; init; } = StartWatch.DefaultLimit;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(UpdateCommand))]
	public partial bool IsLocked { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(UpdateCommand), nameof(CheckCommand), nameof(LaterCommand))]
	public partial bool IsInstalling { get; private set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelCommand))]
	public partial bool IsDownloading { get; private set; }

	[ObservableProperty]
	public partial double DownloadedPercent { get; private set; }

	[RelayCommand(CanExecute = nameof(CanUpdate))]
	private async Task Update()
	{
		if (Program.Files is not { } files || RestartHost is not { } host)
			return;

		(IsInstalling, Note) = (true, "");
		using var cancel = new CancellationTokenSource();

		try
		{
			using var swap = ProgramSwap.Begin(files);
			await Download(files.Download, cancel);

			while (IsLocked)
				await WaitForOtherWork(cancel.Token);

			await Replace(swap, files.Program, host);
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			Note = Message.Of(MessageCode.Cancelled).Sentence();
		}
		catch (Exception exception)
		{
			Note = Message.Of(MessageCode.CouldNotUpdate, AppName).Because(Message.From(exception)).Sentence();
		}
		finally
		{
			(IsInstalling, IsDownloading, _cancel) = (false, false, null);
		}
	}

	private bool CanUpdate() => CanInstall && !IsChecking && !IsInstalling && !IsLocked;

	[RelayCommand(CanExecute = nameof(CanCancel))]
	private void Cancel() => _cancel?.Invoke();

	private bool CanCancel() => IsDownloading;

	private async Task Download(string path, CancellationTokenSource cancel)
	{
		(IsDownloading, DownloadedPercent, _cancel) = (true, 0, cancel.Cancel);
		var progress = new Progress<DownloadProgress>(Show);

		await Task.Run(() => Releases.Download(_offer, Version, path, progress, cancel.Token), cancel.Token);
	}

	private Task WaitForOtherWork(CancellationToken cancel)
	{
		Note = Message.Of(MessageCode.UpdateWaits).Sentence();

		return Task.Delay(WorkCheckInterval, cancel);
	}

	private void Show(DownloadProgress progress)
	{
		if (progress.Total is > 0 and var total)
			DownloadedPercent = 100.0 * progress.Done / total;
	}

	private async Task Replace(ProgramSwap swap, string path, IRestartHost host)
	{
		(IsDownloading, Note, _cancel) = (false, "", null);
		host.Save();
		swap.Install();

		try
		{
			await StartNew(swap, path, host);
		}
		catch
		{
			PutBack(swap, host);
			throw;
		}

		host.Quit();
	}

	private async Task StartNew(ProgramSwap swap, string path, IRestartHost host)
	{
		var (program, args) = Relaunch.Command(path, Environment.GetCommandLineArgs());
		var hasEnded = host.Start(program, args, swap.Update);
		host.Hide();

		if (await StartWatch.Wait(swap.Starting, hasEnded, StartLimit) == StartOutcome.Ended)
			throw new MessageException(MessageCode.UpdateDidNotStart, _offer.Version);
	}

	private static void PutBack(ProgramSwap swap, IRestartHost host)
	{
		try
		{
			swap.PutBack();
		}
		finally
		{
			host.Show();
		}
	}
}
