using System.Diagnostics;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Project;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class ListedChecksumTests
{
	private static readonly string Right = ReleaseChecksum.Of(DataDownload.Valid);
	private static readonly string Wrong = new('a', 64);

	private readonly ListedDownload _download = new();

	public static TheoryData<string> Readable =>
	[
		$"| {ReleaseSite.Asset} | {Right} |",
		$"  |  `{ReleaseSite.Asset}`  |  `{Right.ToUpperInvariant()}`  |  ",
		$"Text\r\n| `{ReleaseSite.Asset}` | `{Right}` |\r\nMore",
		$"| `old-{ReleaseSite.Asset}` | `{Wrong}` |\n| `{ReleaseSite.Asset}` | `{Right}` |",
		$"| `{ReleaseSite.Asset}` | `soon` |\n| `{ReleaseSite.Asset}` | `{Right}` |",
	];

	public static TheoryData<string> Unlisted =>
	[
		"",
		$"The checksum of {ReleaseSite.Asset} is {Right}",
		$"| `other.bin` | `{Right}` |",
		$"| `{ReleaseSite.Asset.ToUpperInvariant()}` | `{Right}` |",
		$"| `{ReleaseSite.Asset}` | `{Right[1..]}` |",
		$"| `{ReleaseSite.Asset}` | `{Right}0` |",
		$"| `{ReleaseSite.Asset}` | `{Right[1..]}g` |",
	];

	[Theory]
	[MemberData(nameof(Readable))]
	public async Task The_row_of_the_file_counts_however_it_is_laid_out(string notes)
	{
		_download.Site.Publish(ReleaseSite.Own, DataDownload.Valid, notes);

		await _download.AssertDownloaded();
	}

	[Fact]
	public async Task The_table_that_the_release_workflow_writes_is_understood()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "The workflow drafts the release on Linux.");
		using var release = new TempFolder();
		File.WriteAllBytes(Path.Combine(release.Path, ReleaseSite.Asset), DataDownload.Valid);

		string[] arguments = [SourceTree.PathOf(".github/scripts/release_checksums.sh"), release.Path, ReleaseSite.Asset];
		using var process = Process.Start(new ProcessStartInfo("bash", arguments) { RedirectStandardOutput = true })!;
		var notes = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);

		_download.Site.Publish(ReleaseSite.Own, DataDownload.Valid, notes);
		await _download.AssertDownloaded();
	}

	[Theory]
	[MemberData(nameof(Unlisted))]
	public async Task A_file_without_a_listed_checksum_is_not_even_downloaded(string notes)
	{
		_download.Site.Publish(ReleaseSite.Own, DataDownload.Valid, notes);

		await _download.AssertRefused();
		Assert.Equal([ReleaseSite.Own, ReleaseSite.Latest], _download.Site.Asked);
	}

	[Fact]
	public async Task A_file_with_another_checksum_is_not_used()
	{
		_download.Site.Publish(ReleaseSite.Own, DataDownload.Valid, ReleaseSite.Table(Wrong));

		await _download.AssertRefused();
	}

	[Fact]
	public async Task A_file_that_no_release_serves_as_listed_is_named_as_the_reason()
	{
		_download.Site.Publish(ReleaseSite.Own, DataDownload.Valid, ReleaseSite.Table(Wrong))
			.Publish(ReleaseSite.Latest, DataDownload.Valid, ReleaseSite.Table(Wrong));

		var result = await _download.Run();

		Assert.Equal(MessageCode.DataChecksumMismatch, result.Reason!.Code);
	}

	[Fact]
	public async Task The_latest_release_helps_out_when_the_file_was_tampered_with()
	{
		_download.Site.Publish(ReleaseSite.Own, DataDownload.Valid, ReleaseSite.Table(Wrong)).Publish(ReleaseSite.Latest, DataDownload.Valid);

		await _download.AssertDownloaded();
	}
}
