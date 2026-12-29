using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ZZMI_Hub.Gui.ViewModels.Mods;

public sealed partial class ModListViewModel : ObservableObject
{
	private List<ModNode> _mods = [];

	[ObservableProperty]
	public partial IReadOnlyList<ModNode> Roots { get; private set; } = [];

	public bool HasMods => _mods.Count > 0;

	public int SelectedCount => _mods.Count(m => m.IsChecked == true);

	public string Summary => $"{SelectedCount} of {_mods.Count}";

	public bool NoneSelected => HasMods && SelectedCount == 0;

	public IReadOnlyList<string>? Chosen => SelectedCount == _mods.Count ? null : Names(selected: true);

	public IReadOnlyList<string> Unselected => Names(selected: false);

	public void Set(IEnumerable<string> names)
	{
		Roots = ModTree.Build(names);
		_mods = [.. Roots.SelectMany(r => r.Leaves)];
		foreach (var mod in _mods)
			mod.PropertyChanged += (_, _) => Changed();

		Changed();
	}

	[RelayCommand]
	private void SelectAll() => Select(true);

	[RelayCommand]
	private void SelectNone() => Select(false);

	private void Select(bool selected)
	{
		foreach (var mod in _mods)
			mod.Select(selected);
	}

	private List<string> Names(bool selected) => [.. _mods.Where(m => (m.IsChecked == true) == selected).Select(m => m.RelativePath!)];

	private void Changed()
	{
		OnPropertyChanged(nameof(HasMods));
		OnPropertyChanged(nameof(SelectedCount));
		OnPropertyChanged(nameof(Summary));
		OnPropertyChanged(nameof(NoneSelected));
		OnPropertyChanged(nameof(Chosen));
	}
}
