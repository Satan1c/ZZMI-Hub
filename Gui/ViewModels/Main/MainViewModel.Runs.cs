using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Analysis;
using ZZMI_Hub.Gui.ViewModels.Results;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Main;

public sealed partial class MainViewModel
{
	[ObservableProperty]
	public partial RunReportViewModel? Report { get; private set; }

	[ObservableProperty]
	public partial AnalysisViewModel? Analysis { get; private set; }

	[ObservableProperty]
	public partial ReportPage Page { get; set; }

	[RelayCommand(CanExecute = nameof(CanRun))]
	private async Task Run()
	{
		var request = new ApiRunRequest
		{
			Path = Path,
			Tools = Selection.SelectedIds,
			Settings = Selection.Settings(),
			DryRun = DryRun,
			Backup = Backup,
			RefreshBackups = RefreshBackups,
			IncludeDisabled = IncludeDisabled,
			Mods = Mods.Chosen,
			DataPath = Data.DataPath,
		};

		try
		{
			await Execute(request, Mods.Unselected);
		}
		finally
		{
			RefreshBackups = false;
		}
	}

	private Action<string>? Revealer => Reveal is null ? null : RevealOrReport;

	private void RevealOrReport(string folder)
	{
		if (FolderReveal.Try(Reveal!, folder) is { } failure)
			Status = failure;
	}

	private async Task Execute(ApiRunRequest request, IReadOnlyList<string> notRun)
	{
		var reveal = Revealer;
		if (await Busy(MessageCode.RunBusy, () => new RunReportViewModel(HubApi.Run(request), request.Path, reveal, notRun)) is not { } report)
			return;

		report.KeepFiltersOf(Report);
		Report = report;
		Status = report.Summary;
		Page = ReportPage.Results;
	}

	[RelayCommand(CanExecute = nameof(CanProcess))]
	private async Task Analyze()
	{
		var request = new ApiAnalyzeRequest { Path = Path, IncludeDisabled = IncludeDisabled, Mods = Mods.Chosen, DataPath = Data.DataPath };
		var notAnalysed = Mods.Unselected;
		var reveal = Revealer;
		if (await Busy(MessageCode.AnalysisBusy, () => new AnalysisViewModel(HubApi.Analyze(request), request.Path, reveal, notAnalysed)) is not { } analysis)
			return;

		analysis.ShowQuiet = Analysis?.ShowQuiet ?? false;
		analysis.CompactValues = Appearance?.CompactValues ?? true;
		Analysis = analysis;
		Status = analysis.Summary;
		Page = ReportPage.Analysis;
	}

	[RelayCommand(CanExecute = nameof(CanStart))]
	private async Task Restore()
	{
		var path = Path;
		if (await Busy(MessageCode.RestoreBusy, () => ToolRunner.Restore(path)) is not { } restore)
			return;

		var messages = restore.FoundNothing ? [Message.Of(MessageCode.NothingToRestore, restore.Root)] : restore.Summary();
		Status = string.Join(' ', messages.Concat(restore.Warnings()).Select(message => message.Sentence()));
	}

	private bool CanStart() => !IsBusy && !AppUpdate.IsInstalling && !string.IsNullOrWhiteSpace(Path);

	private bool CanProcess() => CanStart() && !Mods.NoneSelected;

	private bool CanRun() => CanProcess() && Selection.HasSelection;

	private async Task<T?> Busy<T>(MessageCode status, Func<T> work) where T : class
	{
		IsBusy = true;
		_operations++;
		Status = Words.Of(Message.Of(status));
		try
		{
			return await Task.Run(work);
		}
		catch (Exception exception)
		{
			Status = exception.Sentence();
			return null;
		}
		finally
		{
			IsBusy = false;
		}
	}
}
