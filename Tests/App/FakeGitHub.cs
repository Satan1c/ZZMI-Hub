using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Tests.App;

internal sealed class FakeGitHub : HttpMessageHandler
{
	public const string Sums = "SHA256SUMS";

	private readonly ConcurrentDictionary<string, Func<HttpContent>> _files = new();
	private readonly ConcurrentQueue<string> _asked = new();

	public FakeGitHub() => Client = CheckedRelease.CreateClient(this);

	public HttpClient Client { get; }

	public bool IsDown { get; set; }

	public HttpStatusCode? Refusal { get; set; }

	public Func<Task> BeforeAnswer { get; set; } = () => Task.CompletedTask;

	public IReadOnlyCollection<string> Asked => _asked;

	public static string AssetUrl(string repository, string version, string asset) =>
		$"https://github.com/{repository}/releases/download/v{version}/{asset}";

	public void Serve(string url, byte[] content) => Serve(url, () => new ByteArrayContent(content));

	public void Serve(string url, Func<HttpContent> content) => _files[new Uri(url).AbsoluteUri] = content;

	public void Publish(string repository, string version, params (string Name, byte[] Content)[] assets)
	{
		var sums = string.Concat(assets.Select(asset => $"{ReleaseChecksum.Of(asset.Content)}  {asset.Name}\n"));
		(string Name, byte[] Content)[] files = [.. assets, (Sums, Encoding.UTF8.GetBytes(sums))];

		foreach (var (name, content) in files)
			Serve(AssetUrl(repository, version, name), content);

		var record = Record(repository, version, files);
		Serve(Records(repository) + "latest", record);
		Serve(Records(repository) + "tags/v" + version, record);
	}

	public void PublishSigned(string repository, string version, params (string Name, byte[] Content)[] assets) =>
		Publish(repository, version, [.. assets, .. SigningKey.Main.Signed(SigningKey.Manifest("v" + version, assets))]);

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var url = request.RequestUri!.AbsoluteUri;
		_asked.Enqueue(url);

		await BeforeAnswer();
		cancellationToken.ThrowIfCancellationRequested();

		if (IsDown)
			throw new HttpRequestException("No connection.");

		if (Refusal is { } status)
			return new HttpResponseMessage(status);

		return _files.TryGetValue(url, out var content)
			? new HttpResponseMessage(HttpStatusCode.OK) { Content = content() }
			: new HttpResponseMessage(HttpStatusCode.NotFound);
	}

	private static string Records(string repository) => $"https://api.github.com/repos/{repository}/releases/";

	private static byte[] Record(string repository, string version, IReadOnlyList<(string Name, byte[] Content)> files) =>
		JsonSerializer.SerializeToUtf8Bytes(new
		{
			tag_name = "v" + version,
			body = Notes(files),
			assets = files.Select(file => new { name = file.Name, browser_download_url = AssetUrl(repository, version, file.Name) }),
		});

	private static string Notes(IEnumerable<(string Name, byte[] Content)> files) =>
		"| File | SHA-256 |\n|---|---|\n"
		+ string.Concat(files.Select(file => $"| `{file.Name}` | `{ReleaseChecksum.Of(file.Content)}` |\n"));
}
