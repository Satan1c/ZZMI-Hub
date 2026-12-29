using System.ComponentModel;
using ZZMI_Hub.Gui.ViewModels.Updates;

namespace ZZMI_Hub.Gui.ViewModels.Main;

public sealed partial class MainViewModel
{
	public AppUpdateViewModel AppUpdate
	{
		get;
		init
		{
			field = value;
			value.PropertyChanged += FollowInstalling;
		}
	}

	partial void OnIsBusyChanged(bool value) => LockUpdate();

	private void LockUpdate() => AppUpdate.IsLocked =
		IsBusy || Data.IsBusy || Data.Cache.IsDeleting || LanguageServer.IsBusy
		|| Appearance is { IsInstalling: true } or { Updates.IsBusy: true }
		|| Language is { Updates.IsBusy: true };

	private void FollowInstalling(object? sender, PropertyChangedEventArgs change)
	{
		if (change.PropertyName != nameof(AppUpdateViewModel.IsInstalling))
			return;

		RunCommand.NotifyCanExecuteChanged();
		AnalyzeCommand.NotifyCanExecuteChanged();
		RestoreCommand.NotifyCanExecuteChanged();
		RestartNowCommand.NotifyCanExecuteChanged();
	}
}
