using CommunityToolkit.Mvvm.Input;

namespace ZZMI_Hub.Gui.ViewModels;

public sealed partial class IniFolder(string iniPath, Action<string>? reveal)
{
	public string Path { get; } = System.IO.Path.GetDirectoryName(iniPath)!;

	private bool CanOpen => reveal is not null;

	[RelayCommand(CanExecute = nameof(CanOpen))]
	private void Open() => reveal!(Path);
}
