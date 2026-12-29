using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.ViewModels.Appearance;

public sealed class ThemeOptionViewModel(
	OptionGroup group, ThemeOption option, bool isOn, Action<OptionGroup, ThemeOption, bool> changed,
	bool inherited = false) : ObservableObject
{
	private bool _isOn = isOn;

	public string Name => inherited ? $"{Label} (from {group.OwnerName})" : Label;

	private string Label => option.Name.Length > 0 ? option.Name : option.Id;

	public string? Description => option.Description.Length > 0 ? option.Description : null;

	public bool IsOn
	{
		get => _isOn;
		set
		{
			if (SetProperty(ref _isOn, value))
				changed(group, option, value);
		}
	}
}
