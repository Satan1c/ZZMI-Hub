using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed partial class ToolViewModel(ApiTool tool) : ObservableObject
{
	public ApiTool Tool { get; } = tool;

	public string Id => Tool.Id;

	public string Summary => Tool.Summary;

	[ObservableProperty]
	public partial bool IsSelected { get; set; }

	public bool HasOptions => Tool.Options.Count > 0;

	internal Action<ToolViewModel>? Open { get; set; }

	[RelayCommand]
	private void OpenOptions() => Open?.Invoke(this);
}
