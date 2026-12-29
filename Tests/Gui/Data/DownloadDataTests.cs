using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Gui.ViewModels.Data;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Data;

[Trait("Area", "Gui")]
public sealed class DownloadDataTests : IDisposable
{
	private readonly DataPanel _panel = new();

	public void Dispose() => _panel.Dispose();

	[Fact]
	public async Task The_update_button_downloads_the_data_of_the_latest_release()
	{
		_panel.PublishData();

		await Data.UpdateCommand.ExecuteAsync(null);

		Assert.Equal(Data.OutputPath, Data.DataPath);
		Assert.Equal((true, false, "1"), (Data.IsAvailable, Data.IsBusy, _panel.Row("Characters")));
	}

	[Fact]
	public async Task Data_that_is_already_the_latest_is_not_downloaded_again()
	{
		_panel.PublishData();
		await Data.UpdateCommand.ExecuteAsync(null);
		var first = Data.Progress;
		var asked = Downloads();

		await Data.UpdateCommand.ExecuteAsync(null);

		Assert.NotEqual(first, Data.Progress);
		Assert.Equal(asked, Downloads());
	}

	[Theory]
	[InlineData(HttpStatusCode.InternalServerError)]
	[InlineData(HttpStatusCode.NotFound)]
	public async Task A_download_that_fails_says_why_and_keeps_the_data_in_use(HttpStatusCode answer)
	{
		var used = _panel.WriteData("mine.bin");
		Data.Use(used);
		_panel.GitHub.Refusal = answer;

		await Data.DownloadFromReleaseCommand.ExecuteAsync(null);

		Assert.NotEmpty(Data.Progress);
		Assert.Equal((used, true, false), (Data.DataPath, Data.IsAvailable, Data.IsBusy));
	}

	[Fact]
	public async Task A_download_can_be_cancelled_and_nothing_else_starts_meanwhile()
	{
		_panel.PublishData();
		var (asked, answer) = (new TaskCompletionSource(), new TaskCompletionSource());
		_panel.GitHub.BeforeAnswer = () =>
		{
			asked.TrySetResult();
			return answer.Task;
		};
		Assert.False(Data.CancelCommand.CanExecute(null));

		var download = Data.DownloadFromReleaseCommand.ExecuteAsync(null);
		await asked.Task;
		Assert.False(Data.UpdateCommand.CanExecute(null));
		Assert.False(Data.Cache.DeleteCommand.CanExecute(null));

		Data.CancelCommand.Execute(null);
		answer.SetResult();
		await download;

		Assert.Equal((Wording.Of(MessageCode.Cancelled), null), (Data.Progress, Data.DataPath));
		Assert.True(Data.UpdateCommand.CanExecute(null));
	}

	private FixerDataViewModel Data => _panel.Model;

	private int Downloads() => _panel.GitHub.Asked.Count(url => url.EndsWith(FixerDataStore.DefaultFileName, StringComparison.Ordinal));
}
