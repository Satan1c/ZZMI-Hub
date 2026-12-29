using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Settings;

public enum ReleaseOutcome
{
	Downloaded,
	UpToDate,
	Missing,
	Failed,
}

public sealed record ReleaseFetch<T>(
	ReleaseOutcome Outcome, T? Value, string? Version, Message? Reason = null)
{
	public Message CouldNotDownload(string asset) =>
		Message.Of(MessageCode.CouldNotDownload, asset) with { Cause = Reason };
}

public sealed partial class CheckedRelease(HttpClient client, Func<string?>? token = null, string? checksumAsset = null)
{
	private const long MaxBytes = 64 * 1024 * 1024;

	public Func<TaggedFiles, CancellationToken, Task<Func<string, string>>>? SignedChecksums { get; init; }

	public static readonly HttpClient SharedClient = CreateClient();

	public static HttpClient CreateClient(HttpMessageHandler? handler = null)
	{
		var client = new HttpClient(handler ?? new SocketsHttpHandler { AllowAutoRedirect = false })
		{
			Timeout = TimeSpan.FromSeconds(60),
			MaxResponseContentBufferSize = MaxBytes,
		};
		client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ZZMI-Hub", null));
		return client;
	}

	public async Task<ReleaseFetch<T>> Fetch<T>(
		string repository, string version, string asset,
		Func<string, bool> isCurrent, Func<byte[], T> accept, CancellationToken cancel = default)
	{
		Message? reason = null;
		var allMissing = true;
		var credential = new Credential(token?.Invoke());

		foreach (var source in ReleaseAssets.Sources(repository, version))
		{
			try
			{
				using var record = JsonDocument.Parse(await Get(source.Record, repository, credential, null, cancel));
				var checksum = (await Checksums(record, credential, cancel))(asset);
				if (isCurrent(checksum))
					return new ReleaseFetch<T>(ReleaseOutcome.UpToDate, default, source.Version);

				var bytes = Verified(await Download(record.RootElement, asset, credential, cancel), checksum, asset);
				return new ReleaseFetch<T>(ReleaseOutcome.Downloaded, accept(bytes), source.Version);
			}
			catch (Exception exception) when (IsExpected(exception, cancel))
			{
				allMissing &= IsMissing(exception);
				reason = Prefer(reason, Reason(exception));
			}
		}

		return allMissing
			? new ReleaseFetch<T>(ReleaseOutcome.Missing, default, null)
			: new ReleaseFetch<T>(ReleaseOutcome.Failed, default, null, reason);
	}

	public async Task<ReleaseFetch<IReadOnlyList<byte[]>>> FetchTagged(
		string repository, string version, IReadOnlyList<string> assets, CancellationToken cancel = default)
	{
		var source = ReleaseAssets.Tagged(repository, version);
		var credential = new Credential(token?.Invoke());

		try
		{
			using var record = JsonDocument.Parse(await Get(source.Record, repository, credential, null, cancel));
			var checksums = await Checksums(record, credential, cancel);
			List<byte[]> files = [];

			foreach (var asset in assets)
				files.Add(Verified(await Download(record.RootElement, asset, credential, cancel), checksums(asset), asset));

			return new ReleaseFetch<IReadOnlyList<byte[]>>(ReleaseOutcome.Downloaded, files, source.Version);
		}
		catch (Exception exception) when (IsExpected(exception, cancel))
		{
			return IsMissing(exception)
				? new ReleaseFetch<IReadOnlyList<byte[]>>(ReleaseOutcome.Missing, null, null)
				: new ReleaseFetch<IReadOnlyList<byte[]>>(ReleaseOutcome.Failed, null, null, Reason(exception));
		}
	}

	public async Task<string> LatestTag(string repository, CancellationToken cancel = default) =>
		(await Latest(repository, cancel)).Tag;

	private static bool IsExpected(Exception exception, CancellationToken cancel) => exception switch
	{
		// HttpClient reports a timeout as a cancellation.
		OperationCanceledException => !cancel.IsCancellationRequested,
		_ => exception is HttpRequestException or IOException or UnauthorizedAccessException
			or InvalidDataException or JsonException or MessageException,
	};

	private static Message Prefer(Message? earlier, Message later) =>
		earlier is { Code: MessageCode.DataNeedsNewerHub } ? earlier : later;

	private static Message Reason(Exception exception) =>
		exception is MessageException { Payload.Code: MessageCode.FormatTooNew } tooNew
			? Message.Of(MessageCode.DataNeedsNewerHub).Because(tooNew.Payload)
			: Message.From(exception);

	private static bool IsMissing(Exception exception) =>
		exception is HttpRequestException { StatusCode: HttpStatusCode.NotFound };

	private async Task<byte[]> Get(Uri source, string requested, Credential credential, string? accept, CancellationToken cancel)
	{
		using var response = await Send(source, credential, accept, cancel);
		GitHubApi.EnsureSuccess(response, requested);

		return await response.Content.ReadAsByteArrayAsync(cancel);
	}

	private async Task<HttpResponseMessage> Send(
		Uri source, Credential credential, string? accept, CancellationToken cancel,
		HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
	{
		var response = await GitHubApi.Send(client, source, credential.Token, accept, cancel, completion);
		if (credential.Token is null || !RejectsToken(response))
			return response;

		response.Dispose();
		credential.Token = null;

		return await GitHubApi.Send(client, source, null, accept, cancel, completion);
	}

	private static bool RejectsToken(HttpResponseMessage response) =>
		response.StatusCode == HttpStatusCode.Unauthorized
		|| response.StatusCode == HttpStatusCode.Forbidden && !GitHubApi.LimitReached(response);

	private async Task<Func<string, string>> Checksums(JsonDocument record, Credential credential, CancellationToken cancel)
	{
		if (SignedChecksums is { } signed)
			return await signed(new TaggedFiles(this, record, credential), cancel);

		if (checksumAsset is null)
		{
			var notes = Body(record.RootElement);

			return asset => Listed(ReleaseChecksum.Find(notes, asset), asset);
		}

		var sums = Encoding.UTF8.GetString(await Download(record.RootElement, checksumAsset, credential, cancel));

		return asset => Listed(ReleaseChecksum.FindInSums(sums, asset), asset);
	}

	private static string Listed(string? checksum, string asset) =>
		checksum ?? throw new MessageException(MessageCode.DataChecksumUnpublished, asset);

	private async Task<byte[]> Download(JsonElement record, string asset, Credential credential, CancellationToken cancel)
	{
		var link = DownloadLink(record, asset, credential.Token is not null);

		return await Get(link.Url, asset, credential, link.Accept, cancel);
	}

	private static (Uri Url, string? Accept) DownloadLink(JsonElement record, string asset, bool authenticated)
	{
		foreach (var entry in Assets(record).Where(entry => Text(entry, "name") == asset))
		{
			if (authenticated && Url(entry, "url") is { } api)
				return (api, GitHubApi.OctetStream);
			if (Url(entry, "browser_download_url") is { } browser)
				return (browser, null);
		}

		throw new HttpRequestException($"{asset} is not attached to the release.", null, HttpStatusCode.NotFound);
	}

	private static IEnumerable<JsonElement> Assets(JsonElement record) =>
		record.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array ? assets.EnumerateArray() : [];

	private static Uri? Url(JsonElement entry, string name) =>
		Uri.TryCreate(Text(entry, name), UriKind.Absolute, out var url) ? url : null;

	private static string? Text(JsonElement element, string name) =>
		element.ValueKind == JsonValueKind.Object
		&& element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
			? value.GetString()
			: null;

	private static string Body(JsonElement record) => Text(record, "body") ?? "";

	private static byte[] Verified(byte[] bytes, string checksum, string asset) =>
		ReleaseChecksum.Of(bytes) == checksum
			? bytes
			: throw new MessageException(MessageCode.DataChecksumMismatch, asset);

	internal sealed class Credential(string? token)
	{
		public string? Token { get; set; } = token is not null && GitHubToken.IsUsable(token) ? token : null;
	}
}
