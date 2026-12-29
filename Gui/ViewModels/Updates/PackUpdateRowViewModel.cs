using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Packs;

namespace ZZMI_Hub.Gui.ViewModels.Updates;

public sealed partial class PackUpdateRowViewModel(UpdatablePack pack, Func<PackUpdateRowViewModel, Task> update)
	: ObservableObject
{
	public UpdatablePack Pack { get; } = pack;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanUpdate))]
	[NotifyCanExecuteChangedFor(nameof(UpdateCommand))]
	public partial UpdateState? State { get; set; }

	[ObservableProperty]
	public partial string Text { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanUpdate))]
	[NotifyCanExecuteChangedFor(nameof(UpdateCommand))]
	public partial bool IsLocked { get; set; }

	public bool IsAvailable => State == UpdateState.Available;

	public bool CanUpdate => IsAvailable && !IsLocked;

	[RelayCommand(CanExecute = nameof(CanUpdate))]
	private Task Update() => update(this);

	partial void OnStateChanged(UpdateState? value) => OnPropertyChanged(nameof(IsAvailable));
}
