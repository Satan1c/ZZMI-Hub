using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class UnusualRecordTests
{
	private const string OtherPlace = "https://files.example/data";

	private readonly ListedDownload _download = new();

	[Theory]
	[InlineData("<html>")]
	[InlineData("[]")]
	[InlineData("7")]
	[InlineData("""{ "body": null, "assets": [] }""")]
	[InlineData("""{ "body": 7 }""")]
	public async Task A_release_that_makes_no_sense_makes_way_for_the_latest(string record)
	{
		_download.Site.Publish(ReleaseSite.Latest, DataDownload.Valid).Answer(ReleaseSite.Own, _ => ReleaseSite.Text(record));

		await _download.AssertDownloaded();
	}

	[Theory]
	[InlineData("7")]
	[InlineData($$"""{ "name": "{{ReleaseSite.Asset}}" }""")]
	[InlineData($$"""{ "name": "{{ReleaseSite.Asset}}", "browser_download_url": "not an address" }""")]
	[InlineData($$"""{ "name": "{{ReleaseSite.Asset}}", "browser_download_url": 7 }""")]
	public async Task A_release_without_the_file_makes_way_for_the_latest(string asset)
	{
		_download.Site.Publish(ReleaseSite.Latest, DataDownload.Valid).Answer(ReleaseSite.Own, _ => ReleaseSite.Text(Record(asset)));

		await _download.AssertDownloaded();
	}

	[Fact]
	public async Task The_file_comes_from_where_the_release_says()
	{
		_download.Site.Answer(OtherPlace, _ => ReleaseSite.File(DataDownload.Valid))
			.Answer(ReleaseSite.Own, _ => ReleaseSite.Text(Record($$"""{ "name": "{{ReleaseSite.Asset}}", "browser_download_url": "{{OtherPlace}}" }""")));

		await _download.AssertDownloaded();
		Assert.Equal([ReleaseSite.Own, OtherPlace], _download.Site.Asked);
	}

	private static string Record(string asset)
	{
		var checksum = ReleaseChecksum.Of(DataDownload.Valid);

		return $$"""{ "body": "| {{ReleaseSite.Asset}} | {{checksum}} |", "assets": [{{asset}}] }""";
	}
}
