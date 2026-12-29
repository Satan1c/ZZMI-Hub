using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed class PresetViewModel(ApiPreset preset, Action<ApiPreset> apply, Action<ApiPreset> delete)
{
	public string Id => preset.Id;

	public string Summary => preset.Summary;

	public bool IsUser => preset.IsUser;

	public IRelayCommand ApplyCommand { get; } = new RelayCommand(() => apply(preset));

	public IRelayCommand DeleteCommand { get; } = new RelayCommand(() => delete(preset), () => preset.IsUser);
}
