using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Gui.ViewModels.Results;

public sealed partial class LevelFilterViewModel(ReportLevel level, int count, Action changed) : ObservableObject
{
	public ReportLevel Level { get; } = level;

	public string Label { get; } = $"{level} {count}";

	public bool IsAvailable { get; } = count > 0;

	[ObservableProperty]
	public partial bool IsOn { get; set; } = true;

	partial void OnIsOnChanged(bool value) => changed();
}
