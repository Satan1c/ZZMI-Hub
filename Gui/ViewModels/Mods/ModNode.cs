using CommunityToolkit.Mvvm.ComponentModel;

namespace ZZMI_Hub.Gui.ViewModels.Mods;

public sealed partial class ModNode : ObservableObject
{
	private readonly bool _isLeaf;
	private bool _selected = true;
	private bool _setting;

	public ModNode(string name, string relativePath)
	{
		Name = name;
		RelativePath = relativePath;
		Children = [];
		_isLeaf = true;
	}

	public ModNode(string name, IReadOnlyList<ModNode> children, bool isExpanded)
	{
		Name = name;
		Children = children;
		IsExpanded = isExpanded;

		foreach (var child in children)
			child.PropertyChanged += (_, e) => ChildChanged(e.PropertyName);
	}

	public string Name { get; }

	public string? RelativePath { get; }

	public IReadOnlyList<ModNode> Children { get; }

	[ObservableProperty]
	public partial bool IsExpanded { get; set; }

	public IEnumerable<ModNode> Leaves => _isLeaf ? [this] : Children.SelectMany(c => c.Leaves);

	public bool? IsChecked
	{
		get => _isLeaf ? _selected : FolderState();
		set => Select(value == true);
	}

	private bool? FolderState()
	{
		if (Children.All(c => c.IsChecked == true))
			return true;

		return Children.All(c => c.IsChecked == false) ? false : null;
	}

	public void Select(bool selected)
	{
		if (_isLeaf)
		{
			if (_selected == selected)
				return;

			_selected = selected;
			OnPropertyChanged(nameof(IsChecked));
			return;
		}

		_setting = true;
		foreach (var child in Children)
			child.Select(selected);
		_setting = false;
		OnPropertyChanged(nameof(IsChecked));
	}

	private void ChildChanged(string? property)
	{
		if (!_setting && property == nameof(IsChecked))
			OnPropertyChanged(nameof(IsChecked));
	}
}
