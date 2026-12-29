using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Updates;

[Trait("Area", "Gui")]
public sealed class PackUpdateTests
{
	private readonly List<UpdatablePack> _packs = [];
	private int _reloads;

	private PackUpdatesViewModel Model => field ??= new PackUpdatesViewModel(() => _packs, "themes", () => _reloads++);

	private static PackUpdate Result(UpdateState state, string name) => new(state, Message.Of(
		state switch
		{
			UpdateState.Available => MessageCode.UpdateAvailable,
			UpdateState.Updated => MessageCode.Updated,
			UpdateState.UpToDate => MessageCode.UpdateUpToDate,
			_ => MessageCode.CouldNotUpdate,
		},
		name, "abc1234"));

	private void Add(string name, UpdateState check, UpdateState apply = UpdateState.Updated) =>
		_packs.Add(new UpdatablePack(name, _ => Result(check, name), _ => Result(apply, name)));

	private Task Check() => Model.CheckCommand.ExecuteAsync(null);

	private IEnumerable<UpdateState?> States() => Model.Rows.Select(row => row.State);

	private static PackUpdate Hang(TaskCompletionSource started, CancellationToken cancel)
	{
		started.SetResult();
		cancel.WaitHandle.WaitOne();
		cancel.ThrowIfCancellationRequested();

		throw new InvalidOperationException("The wait ended without a cancellation.");
	}

	[Fact]
	public async Task A_check_shows_the_outcome_of_each_pack_and_offers_only_the_updates()
	{
		Add("A", UpdateState.Available);
		Add("B", UpdateState.UpToDate);
		Add("C", UpdateState.Failed);

		await Check();

		Assert.Equal([UpdateState.Available, UpdateState.UpToDate, UpdateState.Failed], States());
		Assert.Equal([true, false, false], Model.Rows.Select(row => row.UpdateCommand.CanExecute(null)));
		Assert.False(Model.UpdateAllCommand.CanExecute(null));
		Assert.All(Model.Rows.Zip("ABC"), pair => Assert.Contains(pair.Second, pair.First.Text));
	}

	[Fact]
	public async Task Without_a_pack_that_has_a_source_the_check_says_so()
	{
		await Check();

		Assert.Equal(Wording.Of(MessageCode.NothingToDo, "themes"), Model.Status);
	}

	[Fact]
	public async Task Updating_one_pack_leaves_the_others_and_reloads()
	{
		Add("A", UpdateState.Available);
		Add("B", UpdateState.Available);
		await Check();

		await Model.Rows[1].UpdateCommand.ExecuteAsync(null);

		Assert.Equal([UpdateState.Available, UpdateState.Updated], States());
		Assert.Equal(1, _reloads);
	}

	[Fact]
	public async Task Updating_all_goes_on_after_a_failure_and_reloads_once()
	{
		Add("A", UpdateState.Available);
		Add("B", UpdateState.Available, UpdateState.Failed);
		Add("C", UpdateState.Available);
		await Check();

		await Model.UpdateAllCommand.ExecuteAsync(null);

		Assert.Equal([UpdateState.Updated, UpdateState.Failed, UpdateState.Updated], States());
		Assert.Equal(1, _reloads);
	}

	[Theory]
	[InlineData(1, false)]
	[InlineData(2, true)]
	public async Task Updating_all_is_offered_for_more_than_one_update(int updates, bool offered)
	{
		for (var i = 0; i < updates; i++)
			Add($"pack {i}", UpdateState.Available);

		await Check();

		Assert.Equal(offered, Model.UpdateAllCommand.CanExecute(null));
	}

	[Fact]
	public async Task A_failed_update_reloads_nothing()
	{
		Add("A", UpdateState.Available, UpdateState.Failed);
		await Check();

		await Model.Rows[0].UpdateCommand.ExecuteAsync(null);

		Assert.Equal(0, _reloads);
	}

	[Fact]
	public async Task A_check_can_be_cancelled_and_says_what_was_not_checked()
	{
		var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		Add("A", UpdateState.UpToDate);
		_packs.Add(new UpdatablePack("B", cancel => Hang(started, cancel), _ => Result(UpdateState.Updated, "B")));
		Add("C", UpdateState.UpToDate);

		var check = Check();
		await started.Task;
		Assert.False(Model.CheckCommand.CanExecute(null));
		Model.CancelCommand.Execute(null);
		await check;

		var unknown = Wording.Of(MessageCode.NotChecked);
		Assert.Equal([UpdateState.UpToDate, null, null], States());
		Assert.Equal([unknown, unknown], Model.Rows.Skip(1).Select(row => row.Text));
		Assert.Equal((Wording.Of(MessageCode.Cancelled), true), (Model.Status, Model.CheckCommand.CanExecute(null)));
	}

	[Fact]
	public async Task Cancelling_an_update_of_all_keeps_the_ones_done_and_reloads()
	{
		var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		Add("A", UpdateState.Available);
		_packs.Add(new UpdatablePack("B", _ => Result(UpdateState.Available, "B"), cancel => Hang(started, cancel)));
		await Check();

		var update = Model.UpdateAllCommand.ExecuteAsync(null);
		await started.Task;
		Model.CancelCommand.Execute(null);
		await update;

		Assert.Equal([UpdateState.Updated, UpdateState.Available], States());
		Assert.Equal((1, true), (_reloads, Model.Rows[1].UpdateCommand.CanExecute(null)));
	}
}
