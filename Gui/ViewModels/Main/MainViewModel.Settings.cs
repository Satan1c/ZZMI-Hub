using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Gui.ViewModels.Localization;

namespace ZZMI_Hub.Gui.ViewModels.Main;

public sealed partial class MainViewModel
{
	public AppearanceViewModel? Appearance
	{
		get;
		init
		{
			field = value;
			if (value is null)
				return;

			value.PropertyChanged += FollowCompactValues;
			value.PropertyChanged += (_, _) => LockUpdate();
			value.Updates.PropertyChanged += (_, _) => LockUpdate();
		}
	}

	private void FollowCompactValues(object? sender, PropertyChangedEventArgs change)
	{
		if (change.PropertyName == nameof(AppearanceViewModel.CompactValues) && Analysis is { } analysis)
			analysis.CompactValues = Appearance!.CompactValues;
	}

	public LanguageViewModel? Language
	{
		get;
		init
		{
			field = value;
			if (value?.Warning is { } warning)
				Status = warning;

			if (value is not null)
			{
				value.RequireRestart = RequireRestart;
				value.WithdrawRestart = WithdrawRestart;
				value.Updates.PropertyChanged += (_, _) => LockUpdate();
			}
		}
	}

	[ObservableProperty]
	public partial bool ShowSettings { get; set; }

	partial void OnShowSettingsChanged(bool value)
	{
		if (value)
			RefreshUserData();
	}

	public void RefreshUserData()
	{
		Appearance?.Rescan();
		Language?.Rescan();
		Data.RefreshIfChanged();
		_ = LanguageServer.Refresh();
	}

	[RelayCommand]
	private void ToggleSettings() => ShowSettings = !ShowSettings;
}
