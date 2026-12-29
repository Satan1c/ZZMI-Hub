using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.Updates;

public sealed partial class PackUpdatesViewModel(Func<IReadOnlyList<UpdatablePack>> installed, string folder, Action reload)
	: ObservableObject
{
	private CancellationTokenSource? _cancel;

	public ObservableCollection<PackUpdateRowViewModel> Rows { get; } = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanUpdateAll))]
	[NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(UpdateAllCommand), nameof(CancelCommand))]
	public partial bool IsBusy { get; private set; }

	[ObservableProperty]
	public partial string Status { get; private set; } = "";

	public bool CanUpdateAll => !IsBusy && Available().Count > 1;

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task Check() => Run(CheckAll);

	[RelayCommand(CanExecute = nameof(CanUpdateAll))]
	private Task UpdateAll() => Run(cancel => Apply(Available(), cancel));

	[RelayCommand(CanExecute = nameof(IsBusy))]
	private void Cancel() => _cancel?.Cancel();

	private bool CanStart() => !IsBusy;

	private List<PackUpdateRowViewModel> Available() => [.. Rows.Where(row => row.IsAvailable)];

	private Task UpdateOne(PackUpdateRowViewModel row) => Run(cancel => Apply([row], cancel));

	private async Task CheckAll(CancellationToken cancel)
	{
		Rows.Clear();
		foreach (var pack in installed())
			Rows.Add(new PackUpdateRowViewModel(pack, UpdateOne) { Text = Words.Of(Message.Of(MessageCode.PackWaiting)), IsLocked = true });

		if (Rows.Count == 0)
			Status = Message.Of(MessageCode.NothingToDo, folder).Sentence();

		foreach (var row in Rows.ToList())
			Show(row, await Task.Run(() => row.Pack.Check(cancel), cancel));
	}

	private async Task Apply(List<PackUpdateRowViewModel> rows, CancellationToken cancel)
	{
		var changed = false;

		try
		{
			foreach (var row in rows)
			{
				var result = await Task.Run(() => row.Pack.Apply(cancel), cancel);
				Show(row, result);
				changed |= result.State == UpdateState.Updated;
			}
		}
		finally
		{
			if (changed)
				reload();
		}
	}

	private static void Show(PackUpdateRowViewModel row, PackUpdate result) =>
		(row.State, row.Text) = (result.State, result.Message.Sentence());

	private async Task Run(Func<CancellationToken, Task> work)
	{
		using var cancel = new CancellationTokenSource();
		_cancel = cancel;
		IsBusy = true;
		SetLocked(true);
		Status = "";

		try
		{
			await work(cancel.Token);
		}
		catch (OperationCanceledException)
		{
			Status = Message.Of(MessageCode.Cancelled).Sentence();
			foreach (var row in Rows.Where(row => row.State is null))
				row.Text = Message.Of(MessageCode.NotChecked).Sentence();
		}
		finally
		{
			_cancel = null;
			IsBusy = false;
			SetLocked(false);
		}
	}

	private void SetLocked(bool locked)
	{
		foreach (var row in Rows)
			row.IsLocked = locked;
	}
}
