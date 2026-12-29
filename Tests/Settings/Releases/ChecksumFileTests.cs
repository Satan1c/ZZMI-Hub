using System.Text;
using System.Text.Json;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class ChecksumFileTests
{
	private const string Sums = "SHA256SUMS";
	private static readonly byte[] Data = "data"u8.ToArray();
	private static readonly string Right = ReleaseChecksum.Of(Data);
	private static readonly string Wrong = new('a', 64);

	public static TheoryData<string> Matching =>
	[
		$"{Right}  a.bin\n",
		$"{Wrong} *b.bin\r\n{Right.ToUpperInvariant()} *a.bin\r\n",
	];

	public static TheoryData<string> Other =>
	[
		"",
		$"{Wrong}  a.bin\n",
		$"{Right}  b.bin\n",
		$"{Right} a.bin\n",
		$"{Right}  old/a.bin\n",
	];

	[Theory]
	[MemberData(nameof(Matching))]
	public async Task A_file_that_matches_its_line_is_used(string sums)
	{
		var fetch = await Fetch(sums);

		Assert.Equal((ReleaseOutcome.Downloaded, "data"), (fetch.Outcome, fetch.Value));
	}

	[Theory]
	[MemberData(nameof(Other))]
	public async Task A_file_that_does_not_is_refused(string sums) =>
		Assert.Equal(ReleaseOutcome.Failed, (await Fetch(sums)).Outcome);

	private static Task<ReleaseFetch<string>> Fetch(string sums)
	{
		var web = new FakeWeb(request => request.RequestUri!.Segments[^1] switch
		{
			"a.bin" => ReleaseSite.File(Data),
			Sums => ReleaseSite.Text(sums),
			_ => ReleaseSite.Text(Record),
		});

		return new CheckedRelease(CheckedRelease.CreateClient(web), checksumAsset: Sums).Fetch(
			"me/hub", "1.0.0", "a.bin", _ => false, Encoding.UTF8.GetString, TestContext.Current.CancellationToken);
	}

	private static readonly string Record = JsonSerializer.Serialize(new
	{
		assets = new[] { "a.bin", Sums }.Select(name => new { name, browser_download_url = $"https://github.com/{name}" }),
	});
}
