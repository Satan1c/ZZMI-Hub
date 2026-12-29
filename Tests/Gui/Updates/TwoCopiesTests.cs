using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Updates;

[Trait("Area", "Gui")]
public sealed class TwoCopiesTests : IDisposable
{
	private readonly InstalledApp _app = new();

	public void Dispose() => _app.Dispose();

	[Fact]
	public async Task Two_copies_that_update_at_once_keep_the_working_program_when_the_new_version_crashes()
	{
		var second = await _app.Offer(new FakeRestartHost { HasEnded = () => true });
		var secondUpdate = Task.CompletedTask;
		var firstHost = new FakeRestartHost
		{
			OnStart = _ => secondUpdate = second.UpdateCommand.ExecuteAsync(null),
			HasEnded = () => secondUpdate.IsCompleted,
		};
		var first = await _app.Offer(firstHost, TimeSpan.FromMinutes(1));

		await first.UpdateCommand.ExecuteAsync(null);
		await secondUpdate;

		Assert.Equal(InstalledApp.Old, _app.Program);
		Assert.True(_app.IsUntouched);
		Assert.Equal("show", firstHost.Calls[^1]);
	}

	[Fact]
	public async Task A_copy_does_not_disturb_the_download_of_another_one()
	{
		var (first, second) = (await _app.Offer(new FakeRestartHost()), await _app.Offer(new FakeRestartHost()));
		var (asked, answer) = (new TaskCompletionSource(), new TaskCompletionSource());
		_app.GitHub.BeforeAnswer = () =>
		{
			asked.TrySetResult();

			return answer.Task;
		};

		var update = first.UpdateCommand.ExecuteAsync(null);
		await asked.Task;
		await second.UpdateCommand.ExecuteAsync(null);
		Assert.Contains("another copy", second.Note);

		answer.SetResult();
		await update;
		Assert.Equal((InstalledApp.New, ""), (_app.Program, first.Note));
	}
}
