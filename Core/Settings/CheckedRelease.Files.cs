using System.Text.Json;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Settings;

public readonly record struct LatestRelease(string Tag, IReadOnlyList<string> Assets);

public sealed partial class CheckedRelease
{
	public TimeSpan StallLimit { get; init; } = TimeSpan.FromSeconds(60);

	public long MaxSavedBytes { get; init; } = 512 * 1024 * 1024;

	public async Task<LatestRelease> Latest(string repository, CancellationToken cancel = default)
	{
		var credential = new Credential(token?.Invoke());
		using var record = JsonDocument.Parse(await Get(ReleaseAssets.LatestRecord(repository), repository, credential, null, cancel));
		var tag = Text(record.RootElement, "tag_name") ?? throw new MessageException(MessageCode.LatestReleaseUntagged, repository);

		return new LatestRelease(tag, [.. Assets(record.RootElement).Select(entry => Text(entry, "name")).OfType<string>()]);
	}

	public async Task<TaggedFiles> OpenTagged(string repository, string version, CancellationToken cancel = default)
	{
		var credential = new Credential(token?.Invoke());
		var record = JsonDocument.Parse(await Get(ReleaseAssets.Tagged(repository, version).Record, repository, credential, null, cancel));

		return new TaggedFiles(this, record, credential);
	}

	public sealed class TaggedFiles : IDisposable
	{
		private readonly CheckedRelease _release;
		private readonly JsonDocument _record;
		private readonly Credential _credential;

		internal TaggedFiles(CheckedRelease release, JsonDocument record, Credential credential) =>
			(_release, _record, _credential) = (release, record, credential);

		public string? Tag => Text(_record.RootElement, "tag_name");

		public void Dispose() => _record.Dispose();

		public async Task<byte[]> Read(string asset, int maxBytes, CancellationToken cancel = default)
		{
			var download = new FileDownload(_release.StallLimit, null);

			return await Receive(asset, content => download.Load(content, maxBytes, cancel), cancel)
				?? throw new MessageException(MessageCode.ReleaseFileTooLarge, asset, maxBytes);
		}

		public async Task Save(
			string asset, string checksum, string path, IProgress<DownloadProgress>? progress = null, CancellationToken cancel = default)
		{
			var download = new FileDownload(_release.StallLimit, progress);

			var saved = await Receive(asset, content => download.Save(content, path, _release.MaxSavedBytes, cancel), cancel)
				?? throw new MessageException(MessageCode.ReleaseFileTooLarge, asset, _release.MaxSavedBytes);
			if (saved == checksum)
				return;

			AtomicFile.Discard(path);
			throw new MessageException(MessageCode.DataChecksumMismatch, asset);
		}

		private async Task<T> Receive<T>(string asset, Func<HttpContent, Task<T>> read, CancellationToken cancel)
		{
			var link = DownloadLink(_record.RootElement, asset, _credential.Token is not null);
			using var response = await _release.Send(link.Url, _credential, link.Accept, cancel, HttpCompletionOption.ResponseHeadersRead);
			GitHubApi.EnsureSuccess(response, asset);

			return await read(response.Content);
		}
	}
}
