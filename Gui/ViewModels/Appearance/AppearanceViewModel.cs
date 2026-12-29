using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Gui.ViewModels.Wording;
using HubMessage = ZZMI_Hub.Core.Messages.Message;

namespace ZZMI_Hub.Gui.ViewModels.Appearance;

public enum FirstRun
{
	Done,
	Downloading,
	Failed,
}

public sealed partial class AppearanceViewModel : ObservableObject
{
	public const string DefaultThemeId = "street";

	private readonly IThemeHost _host;
	private readonly IPathPicker _picker;
	private readonly HubSettings _settings;
	private readonly ThemeUpdates _updates;
	private readonly OverlayChoice _choice;
	private string _version = "0.0.0";
	private List<Theme> _installed = [];
	private List<ThemeStamp> _listed = [];
	private string? _unshown;

	public AppearanceViewModel(
		IThemeHost host, IPathPicker picker, HubSettings settings, string? themesFolder = null,
		PackUpdater? updater = null)
	{
		(_host, _picker, _settings) = (host, picker, settings);
		_updates = new ThemeUpdates(updater ?? new PackUpdater());
		ThemesFolder = themesFolder ?? AppFolders.Themes;
		Updates = new PackUpdatesViewModel(UpdatableThemes, ThemesFolder, () => Reload(InUse.Id));
		ReduceMotion = settings.ReduceMotion;
		CompactValues = settings.CompactValues;
		Download = new ThemeDownload(CheckedRelease.SharedClient, () => GitHubToken.ForRequests(settings.GitHubToken));
		_choice = new OverlayChoice(settings);
		Reload(settings.Theme ?? ThemeManifest.PlainId);
	}

	public string ThemesFolder { get; }

	public string AppFolder { get; init; } = AppFolders.Root;

	public ThemeDownload Download { get; init; }

	public ObservableCollection<ThemeCardViewModel> Themes { get; } = [];

	public ObservableCollection<OverlayViewModel> Overlays { get; } = [];

	public ObservableCollection<ThemeOptionViewModel> Options { get; } = [];

	public bool HasOptions => Options.Count > 0;

	public bool HasOverlays => Overlays.Count > 0;

	public IReadOnlyList<string> Problems => [.. Applied.Problems.Select(p => p.Sentence())];

	public bool HasProblems => Applied.Problems.Count > 0;

	public PackUpdatesViewModel Updates { get; }

	[ObservableProperty]
	public partial ThemeCardViewModel? Current { get; private set; }

	private ThemeCardViewModel InUse =>
		Current ?? throw new InvalidOperationException("No theme has been chosen; the constructor chooses one before anything else reads it.");

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Lifts), nameof(PresetStrip), nameof(Problems), nameof(HasProblems))]
	public partial Theme Applied { get; private set; } = Theme.Plain;

	public bool Lifts => Applied.Number("shape.shadow") > 0;

	public bool PresetStrip => Applied.Text("textures.presets") != "none";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsDownloading), nameof(DownloadFailed))]
	public partial FirstRun FirstRun { get; private set; }

	public bool IsDownloading => FirstRun == FirstRun.Downloading;

	public bool DownloadFailed => FirstRun == FirstRun.Failed;

	[ObservableProperty]
	public partial bool IsInstalling { get; private set; }

	[ObservableProperty]
	public partial string Message { get; private set; } = "";

	[ObservableProperty]
	public partial bool ReduceMotion { get; set; }

	[ObservableProperty]
	public partial bool CompactValues { get; set; }

	public async Task Start(string version)
	{
		_version = version;
		WritePlain();

		var installed = InstalledDefault();
		if (_settings.Theme is null)
		{
			if (installed is null)
			{
				await FetchDefault();
				return;
			}

			Choose(installed);
		}

		await RefreshDefault(installed);
	}

	private ThemeCardViewModel? InstalledDefault() =>
		Themes.FirstOrDefault(t => t.Id == DefaultThemeId && t.IsSupported);

	private async Task RefreshDefault(ThemeCardViewModel? installed)
	{
		if (installed is null)
			return;

		var result = await InstallDefault();

		if (result is { Theme: not null, UpToDate: false })
			Reload(InUse.Id);
	}

	private async Task<ThemeInstall> InstallDefault()
	{
		IsInstalling = true;

		try
		{
			return await Download.Install(_settings.AppRepository, _version, ThemeDownload.StreetAsset, ThemesFolder, DefaultThemeId);
		}
		finally
		{
			IsInstalling = false;
		}
	}

	[RelayCommand]
	private Task Retry() => FetchDefault();

	private async Task FetchDefault()
	{
		FirstRun = FirstRun.Downloading;

		var result = await InstallDefault();

		if (result is not { Theme: { } theme })
		{
			FirstRun = FirstRun.Failed;
			Message = result.FailureOrDefault(ThemeDownload.StreetAsset).Sentence();
			return;
		}

		FirstRun = FirstRun.Done;
		Message = result.UpToDate
			? HubMessage.Of(MessageCode.UpdateUpToDate, ThemeUpdates.NameOf(theme)).Sentence()
			: Installed(theme);
		Reload(theme.Id);
	}

	[RelayCommand]
	private async Task InstallFile()
	{
		if (await _picker.PickFile("Choose a theme (.zip)") is not { } file)
			return;

		try
		{
			await using var zip = File.OpenRead(file);
			var theme = ThemePackage.Install(zip, Path.GetFileName(file), ThemesFolder);
			Message = Installed(theme);
			Reload(theme.IsOverlay ? InUse.Id : theme.Id);
		}
		catch (Exception exception)
			when (exception is MessageException or InvalidDataException or IOException or UnauthorizedAccessException)
		{
			Message = Failed(MessageCode.CouldNotInstall, Path.GetFileName(file), exception);
		}
	}

	private List<UpdatablePack> UpdatableThemes() =>
	[
		.. ThemeUpdates.Updatable(ThemesFolder).Select(theme => new UpdatablePack(
			ThemeUpdates.NameOf(theme),
			cancel => _updates.Check(theme, cancel),
			cancel => _updates.Apply(theme, ThemesFolder, cancel))),
	];

	private void WritePlain()
	{
		try
		{
			if (PlainTheme.Refresh(ThemesFolder, _version))
				Reload(InUse.Id);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Message = Failed(MessageCode.CouldNotWrite, Path.Combine(ThemesFolder, ThemeManifest.PlainId), exception);
		}
	}

	private static string Failed(MessageCode code, string what, Exception exception) =>
		HubMessage.Of(code, what).Because(HubMessage.From(exception)).Sentence();

	private static string Installed(Theme theme)
	{
		var installed = HubMessage.Of(MessageCode.Installed, theme.Name);
		var described = theme.Unsupported is { } reason ? installed.Because(reason) : installed;

		return described.Sentence();
	}

	[RelayCommand]
	private void OpenFolder() => Reveal(ThemesFolder);

	[RelayCommand]
	private void OpenAppFolder() => Reveal(AppFolder);

	private void Reveal(string folder)
	{
		if (FolderReveal.Create(_host.Reveal, folder) is { } failure)
			Message = failure;
	}

	public void Remember(HubSettings settings)
	{
		settings.Theme = FirstRun == FirstRun.Done ? _unshown ?? InUse.Id : null;
		settings.ReduceMotion = ReduceMotion;
		settings.CompactValues = CompactValues;
		_choice.Remember(settings);
	}

	public void Rescan()
	{
		var listing = ThemeListing.Of(InstalledThemes.List(ThemesFolder));
		if (listing.Stamps().SequenceEqual(_listed))
			return;

		var inUse = InUse.Theme;
		var missing = inUse.Id != ThemeManifest.PlainId && listing.Themes.All(t => t.Id != inUse.Id);
		var id = InUse.Id;
		Reload(id, listing, missing ? inUse : null);
		_unshown = InUse.Id == id ? null : id;
	}

	private void Reload(string id) => Reload(id, ThemeListing.Of(InstalledThemes.List(ThemesFolder)));

	private void Reload(string id, ThemeListing listing, Theme? keep = null)
	{
		var (installed, problems) = listing;
		_listed = listing.Stamps();

		if (keep is not null)
			installed = [.. installed, keep];

		_installed = installed;

		var plain = installed.FirstOrDefault(t => t.Id == ThemeManifest.PlainId && t.IsSupported) ?? Theme.Plain;
		Themes.Clear();
		foreach (var theme in installed.Where(t => t.Id != ThemeManifest.PlainId && !t.IsOverlay).Prepend(plain))
			Themes.Add(new ThemeCardViewModel(theme, Pick));

		ShowOverlays();

		var sourceProblems = installed.Select(t => t.Source.Problem).OfType<HubMessage>();
		var shown = problems.Concat(sourceProblems).Select(m => m.Sentence()).ToList();
		if (shown.Count > 0)
			Message = string.Join("; ", shown);

		Choose(Themes.FirstOrDefault(t => t.Id == id && t.IsSupported) ?? Themes[0]);
	}

	private void Pick(ThemeCardViewModel card)
	{
		if (FirstRun == FirstRun.Failed)
			FirstRun = FirstRun.Done;

		Choose(card);
	}

	private void Choose(ThemeCardViewModel card)
	{
		_unshown = null;
		foreach (var theme in Themes)
			theme.IsSelected = theme == card;

		Current = card;
		Options.Clear();
		foreach (var option in OptionsOf(card.Theme))
			Options.Add(option);

		OnPropertyChanged(nameof(HasOptions));
		Recompose();
	}

	private void Recompose()
	{
		Applied = InstalledThemes.Compose(InUse.Theme, _installed, _choice.Current);
		_host.Apply(Applied);
	}

	private IEnumerable<ThemeOptionViewModel> OptionsOf(Theme owner) =>
		owner.OptionGroups.SelectMany(group => group.Options.Select(option =>
			new ThemeOptionViewModel(group, option, _choice.IsOn(group, option), Switched, group.OwnerId != owner.Id)));

	private void Switched(OptionGroup group, ThemeOption option, bool on)
	{
		_choice.Switched(group, option, on);
		Recompose();
	}

	private void ShowOverlays()
	{
		var overlays = _installed.Where(t => t.IsOverlay).ToList();
		_choice.Offer(overlays);

		Overlays.Clear();
		foreach (var overlay in overlays)
			Overlays.Add(new OverlayViewModel(
				overlay, _choice.IsTicked(overlay.Id), OptionsOf(overlay), OverlayToggled, MoveOverlay));

		_choice.Arrange(Overlays);
		OnPropertyChanged(nameof(HasOverlays));
	}

	private void OverlayToggled(OverlayViewModel overlay)
	{
		_choice.Tick(overlay.Id, overlay.IsEnabled);
		_choice.Arrange(Overlays);
		Recompose();
	}

	private void MoveOverlay(OverlayViewModel overlay, int step)
	{
		if (!_choice.Move(overlay.Id, step))
			return;

		_choice.Arrange(Overlays);
		Recompose();
	}
}
