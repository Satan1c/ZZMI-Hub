using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Gui.Themes;

namespace ZZMI_Hub.Gui.ViewModels.Appearance;

public sealed partial class OverlayViewModel : ObservableObject
{
	private readonly Action<OverlayViewModel> _toggled;
	private readonly Action<OverlayViewModel, int> _move;
	private bool _isEnabled;

	public OverlayViewModel(
		Theme theme, bool isEnabled, IEnumerable<ThemeOptionViewModel> options,
		Action<OverlayViewModel> toggled, Action<OverlayViewModel, int> move)
	{
		(Theme, _isEnabled, _toggled, _move) = (theme, isEnabled, toggled, move);
		Options = [.. options];
	}

	public Theme Theme { get; }

	public string Id => Theme.Id;

	public string Name => Theme.Name;

	public bool IsSupported => Theme.IsSupported;

	public string Note => ThemeCardViewModel.NoteOf(Theme);

	public ObservableCollection<ThemeOptionViewModel> Options { get; }

	public bool IsEnabled
	{
		get => _isEnabled;
		set
		{
			if (SetProperty(ref _isEnabled, value))
				_toggled(this);
		}
	}

	[RelayCommand]
	private void MoveUp() => _move(this, -1);

	[RelayCommand]
	private void MoveDown() => _move(this, 1);
}
