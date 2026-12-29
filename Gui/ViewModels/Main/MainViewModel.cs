using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Gui.ViewModels.Data;
using ZZMI_Hub.Gui.ViewModels.LanguageServer;
using ZZMI_Hub.Gui.ViewModels.Mods;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Main;

public enum ReportPage
{
	Results,
	Analysis,
}

public sealed partial class MainViewModel : ObservableObject
{
	private readonly IPathPicker _picker;
	private readonly HubSettings _settings;

	public MainViewModel(IPathPicker picker, ApiCatalog catalog, HubSettings? settings = null)
	{
		_picker = picker;
		_settings = settings ?? new HubSettings();
		Selection = new ToolSelectionViewModel(catalog);
		GitHubAccess = new GitHubTokenViewModel(_settings);
		LanguageServer = LanguageServerViewModel.Create(CheckedRelease.SharedClient, GitHubAccess.Current, picker);
		Data = new FixerDataViewModel(picker)
		{
			Token = GitHubAccess.Current,
			GitHub = new AssetSource.GitHub(_settings.AssetRepository, Branch: AssetSource.BranchOf(_settings.AssetRepository)),
			LodsOnGitHub = new AssetSource.GitHub(_settings.LodRepository),
			Lods = new AssetSource.GitHub(_settings.LodRepository),
			AppRepository = _settings.AppRepository,
		};
		AppUpdate = new AppUpdateViewModel
		{
			Releases = new AppReleases(CheckedRelease.SharedClient, GitHubAccess.Current),
			Repository = _settings.AppRepository,
		};

		Selection.PropertyChanged += (_, _) =>
		{
			RunCommand.NotifyCanExecuteChanged();
			SavePresetCommand.NotifyCanExecuteChanged();
		};
		Mods.PropertyChanged += (_, _) =>
		{
			RunCommand.NotifyCanExecuteChanged();
			AnalyzeCommand.NotifyCanExecuteChanged();
		};
		Data.PropertyChanged += (_, _) => LockUpdate();
		Data.Cache.PropertyChanged += (_, _) => LockUpdate();
		LanguageServer.PropertyChanged += (_, _) => LockUpdate();
		Selection.DeletePreset = DeletePreset;
		Selection.SuggestLayouts = (choice, kind) =>
			Task.Run(() => HubApi.SuggestLayouts(new ApiLayoutRequest(choice.IniPath, choice.Name, kind, Data.DataPath)));
		Apply(_settings);

		if (catalog.Problems.Count > 0)
			Status = string.Join(" ", catalog.Problems.Select(Words.Sentence));
	}

	public ToolSelectionViewModel Selection { get; }

	public FixerDataViewModel Data { get; }

	public GitHubTokenViewModel GitHubAccess { get; }

	public LanguageServerViewModel LanguageServer { get; }

	public ModListViewModel Mods { get; } = new();

	public Action<string>? Reveal { get; init => AppUpdate.OpenAddress = field = value; }

	public string Version { get; init => Data.Version = AppUpdate.Version = field = value; } = "dev";

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(RunCommand), nameof(AnalyzeCommand), nameof(RestoreCommand))]
	public partial string Path { get; set; } = "";

	[ObservableProperty]
	public partial bool DryRun { get; set; }

	[ObservableProperty]
	public partial bool Backup { get; set; } = true;

	[ObservableProperty]
	public partial bool RefreshBackups { get; set; }

	[ObservableProperty]
	public partial bool IncludeDisabled { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(RunCommand), nameof(AnalyzeCommand), nameof(RestoreCommand))]
	public partial bool IsBusy { get; private set; }

	[ObservableProperty]
	public partial string Status { get; private set; } = Message.Of(MessageCode.ChoosePath).Sentence();

	public void Tell(Message message) => Status = message.Sentence();

	[ObservableProperty]
	public partial string Notice { get; private set; } = "";

	public void Pin(Message message) => Notice = message.Sentence();

	public string NoticeBadge { get; } = Message.Of(MessageCode.NoticeBadge).Sentence();

	public HubSettings Remember()
	{
		(_settings.Tools, _settings.Options) = Selection.Remembered();
		_settings.LastPath = string.IsNullOrWhiteSpace(Path) ? null : Path;
		_settings.DataPath = Data.DataPath;
		_settings.LodClone = Data.LodClone;
		_settings.AssetClone = Data.AssetClone;
		_settings.DataSource = Data.Source;
		_settings.CheckForUpdates = AppUpdate.CheckAtStart;
		(_settings.DryRun, _settings.Backup, _settings.IncludeDisabled) = (DryRun, Backup, IncludeDisabled);
		Appearance?.Remember(_settings);
		Language?.Remember(_settings);
		return _settings;
	}

	private void Apply(HubSettings settings)
	{
		Selection.Restore(settings.Tools, settings.Options);
		Data.Use(settings.DataPath);
		Data.LodClone = settings.LodClone;
		Data.AssetClone = settings.AssetClone;
		Data.Source = settings.DataSource;
		AppUpdate.CheckAtStart = settings.CheckForUpdates;
		(DryRun, Backup, IncludeDisabled) = (settings.DryRun, settings.Backup, settings.IncludeDisabled);
		Path = settings.LastPath ?? "";
	}

	[RelayCommand]
	private async Task Browse()
	{
		if (await _picker.PickFolder("Choose a mods folder") is { } folder)
			Path = folder;
	}
}
