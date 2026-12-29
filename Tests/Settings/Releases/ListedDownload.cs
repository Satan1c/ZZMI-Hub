using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Tests.Settings.Releases;

internal sealed class ListedDownload
{
	public ReleaseSite Site { get; } = new();

	public Task<ReleaseFetch<byte[]>> Run(string? token = null) =>
		new CheckedRelease(CheckedRelease.CreateClient(Site.Web), () => token).Fetch(
			ReleaseSite.Repository, ReleaseSite.Version, ReleaseSite.Asset, _ => false, bytes => bytes, TestContext.Current.CancellationToken);

	public async Task AssertDownloaded(string? token = null) => Assert.Equal(DataDownload.Valid, (await Run(token)).Value);

	public async Task AssertRefused(string? token = null) => Assert.Equal(ReleaseOutcome.Failed, (await Run(token)).Outcome);
}
