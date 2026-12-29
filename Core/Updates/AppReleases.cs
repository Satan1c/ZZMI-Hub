using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Updates;

public sealed class AppReleases(HttpClient client, Func<string?>? token = null, UpdateKeys? keys = null)
{
	private readonly CheckedRelease _release = new(client, token);
	private readonly SignedManifests _manifests = new(keys);

	public async Task<UpdateOffer?> Newer(string repository, string running, string runtime, CancellationToken cancel = default)
	{
		var latest = await Latest(repository, cancel);
		if (!ReleaseVersion.IsNewer(latest.Tag, running))
			return null;

		var asset = ProgramAssets.For(runtime);

		return new UpdateOffer(repository, latest.Tag, asset is not null && latest.Assets.Contains(asset) ? asset : null);
	}

	public async Task Download(
		UpdateOffer offer, string running, string path, IProgress<DownloadProgress>? progress = null, CancellationToken cancel = default)
	{
		using var files = await _release.OpenTagged(offer.Repository, offer.Version, cancel);
		var manifest = await _manifests.Read(files, cancel);

		await files.Save(offer.Asset!, manifest.ChecksumFor(offer, running), path, progress, cancel);
	}

	private async Task<LatestRelease> Latest(string repository, CancellationToken cancel)
	{
		try
		{
			return await _release.Latest(repository, cancel);
		}
		catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
		{
			throw new MessageException(MessageCode.AppReleaseMissing, repository);
		}
	}
}
