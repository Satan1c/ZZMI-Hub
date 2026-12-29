using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class DataDownloadTests : IDisposable
{
	private readonly DataDownload _download = new();

	public static TheoryData<byte[]> Damaged => ["{ nope"u8.ToArray(), DataDownload.Valid[..(DataDownload.Valid.Length / 2)], Array.Empty<byte>()];

	private ReleaseSite Site => _download.Site;

	public void Dispose() => _download.Dispose();

	[Fact]
	public async Task The_data_of_the_apps_own_version_replaces_the_file()
	{
		Site.PublishSigned(ReleaseSite.Own, DataDownload.Valid).PublishSigned(ReleaseSite.Latest, "newer"u8.ToArray());

		var result = await _download.Run();

		Assert.Equal((true, true), (result.Succeeded, result.Changed));
		Assert.Equal(DataDownload.Valid, _download.Content);
		Assert.Contains("v" + ReleaseSite.Version, result.Message.Args);
	}

	[Fact]
	public async Task A_version_that_was_never_released_takes_the_latest_data()
	{
		Site.PublishSigned(ReleaseSite.Latest, DataDownload.Valid);

		var result = await _download.Run();

		Assert.Equal((true, true), (result.Succeeded, result.Changed));
		Assert.Equal(DataDownload.Valid, _download.Content);
	}

	[Fact]
	public async Task The_first_download_makes_the_folder()
	{
		Site.PublishSigned(ReleaseSite.Own, DataDownload.Valid);
		Directory.Delete(Path.GetDirectoryName(_download.File)!, recursive: true);

		var result = await _download.Run();

		Assert.True(result.Changed);
		Assert.Equal(DataDownload.Valid, _download.Content);
	}

	[Fact]
	public async Task Without_any_release_nothing_changes()
	{
		var result = await _download.Run();

		Assert.Equal((false, MessageCode.NoReleaseData), (result.Succeeded, result.Message.Code));
		_download.AssertUntouched();
	}

	[Fact]
	public async Task Data_that_is_already_there_is_not_downloaded_again()
	{
		Site.PublishSigned(ReleaseSite.Own, DataDownload.Valid,
			SigningKey.Main.Signed(SigningKey.Manifest("v" + ReleaseSite.Version, (ReleaseSite.Asset, _download.Content))));

		var result = await _download.Run();

		Assert.Equal((true, false), (result.Succeeded, result.Changed));
		Assert.DoesNotContain(ReleaseSite.Page(ReleaseSite.Own), Site.Asked);
		_download.AssertUntouched();
	}

	[Fact]
	public async Task Data_made_for_a_newer_app_says_so_whatever_the_latest_release_answers()
	{
		Site.PublishSigned(ReleaseSite.Own, DataDownload.TooNew).Answer(ReleaseSite.Latest, _ => ReleaseSite.Status(HttpStatusCode.InternalServerError));

		var result = await _download.Run();

		Assert.False(result.Succeeded);
		Assert.Equal(MessageCode.DataNeedsNewerHub, result.Message.Cause!.Code);
		_download.AssertUntouched();
	}

	[Theory]
	[MemberData(nameof(Damaged))]
	public async Task Damaged_data_is_not_installed(byte[] data)
	{
		Site.PublishSigned(ReleaseSite.Own, data);

		Assert.False((await _download.Run()).Succeeded);
		_download.AssertUntouched();
	}

	[Fact]
	public async Task A_place_that_cannot_be_written_ends_the_download()
	{
		Site.PublishSigned(ReleaseSite.Own, DataDownload.Valid).PublishSigned(ReleaseSite.Latest, DataDownload.Valid);
		File.Delete(_download.File);
		Directory.CreateDirectory(_download.File);

		var result = await _download.Run();

		Assert.False(result.Succeeded);
		Assert.DoesNotContain(ReleaseSite.Latest, Site.Asked);
		Assert.Equal([_download.File], Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(_download.File)!));
	}

	[Fact]
	public async Task A_release_that_takes_too_long_makes_way_for_the_latest()
	{
		Site.PublishSigned(ReleaseSite.Latest, DataDownload.Valid).Answer(ReleaseSite.Own, _ => throw new TaskCanceledException("timeout"));

		Assert.True((await _download.Run()).Changed);
	}

	[Fact]
	public async Task A_cancelled_download_changes_nothing()
	{
		using var cancel = new CancellationTokenSource();
		Site.PublishSigned(ReleaseSite.Own, DataDownload.Valid).Answer(ReleaseSite.Page(ReleaseSite.Own), _ =>
		{
			cancel.Cancel();
			throw new TaskCanceledException("cancelled");
		});

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _download.Run(cancel: cancel.Token));

		_download.AssertUntouched();
	}
}
