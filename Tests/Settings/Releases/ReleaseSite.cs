using System.Net;
using System.Text.Json;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings.Releases;

internal sealed class ReleaseSite
{
	public const string Repository = "me/hub";
	public const string Version = "1.2.3";
	public const string Asset = FixerDataStore.DefaultFileName;

	public const string Own = "https://api.github.com/repos/me/hub/releases/tags/v1.2.3";
	public const string Latest = "https://api.github.com/repos/me/hub/releases/latest";

	private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> _pages = [];

	public ReleaseSite() => Web = new FakeWeb(Respond);

	public FakeWeb Web { get; }

	public HttpStatusCode? Refusal { get; set; }

	public IEnumerable<string> Asked => Web.Requests.Select(request => request.RequestUri!.AbsoluteUri);

	public static string Table(string checksum, string asset = Asset) => $"## Checksums\n\n| File | SHA-256 |\n|---|---|\n| `{asset}` | `{checksum}` |\n";

	public static string Tag(string release) => release == Latest ? "v1.3.0" : "v" + Version;

	public static string Page(string release, string asset = Asset) => $"https://github.com/me/hub/releases/download/{Tag(release)}/{asset}";

	public static string Api(string release, string asset = Asset) => $"https://api.github.com/repos/me/hub/releases/assets/{Tag(release)}/{asset}";

	public static HttpResponseMessage Status(HttpStatusCode code) => new(code);

	public static HttpResponseMessage File(byte[] content) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(content) };

	public static HttpResponseMessage Text(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text) };

	public ReleaseSite Answer(string address, Func<HttpRequestMessage, HttpResponseMessage> page)
	{
		_pages[address] = page;

		return this;
	}

	public ReleaseSite Repeat(string address, string elsewhere) => Answer(elsewhere, _pages[address]);

	public ReleaseSite Publish(string release, byte[] data, string? notes = null) =>
		Publish(release, notes ?? Table(ReleaseChecksum.Of(data)), (Asset, data));

	public ReleaseSite PublishSigned(string release, byte[] data) =>
		PublishSigned(release, data, SigningKey.Main.Signed(SigningKey.Manifest(Tag(release), (Asset, data))));

	public ReleaseSite PublishSigned(string release, byte[] data, IEnumerable<(string Name, byte[] Content)> signed) =>
		Publish(release, Table(ReleaseChecksum.Of(data)), [(Asset, data), .. signed]);

	private ReleaseSite Publish(string release, string notes, params (string Name, byte[] Content)[] files)
	{
		foreach (var (name, content) in files)
			Answer(Page(release, name), _ => File(content)).Answer(Api(release, name), _ => File(content));

		var record = Record(release, notes, files.Select(file => file.Name));

		return Answer(release, _ => Text(record));
	}

	private HttpResponseMessage Respond(HttpRequestMessage request)
	{
		if (Refusal is { } refusal && request.Headers.Authorization is not null)
			return Status(refusal);

		return _pages.TryGetValue(request.RequestUri!.AbsoluteUri, out var page) ? page(request) : Status(HttpStatusCode.NotFound);
	}

	private static string Record(string release, string notes, IEnumerable<string> assets) => JsonSerializer.Serialize(new
	{
		tag_name = Tag(release),
		body = notes,
		assets = assets.Prepend("other.zip").Select(name => new { name, url = Api(release, name), browser_download_url = Page(release, name) }),
	});
}
