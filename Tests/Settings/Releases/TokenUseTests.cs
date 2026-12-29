using System.Net;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class TokenUseTests
{
	private const string Token = "ghp_secret123";
	private const string Storage = "https://objects.githubusercontent.com/signed/data?sig=1";
	private static readonly string Api = ReleaseSite.Api(ReleaseSite.Own);

	private readonly ListedDownload _download = new();

	public TokenUseTests() => Site.Publish(ReleaseSite.Own, DataDownload.Valid);

	private ReleaseSite Site => _download.Site;

	private IEnumerable<string> AskedWithToken => Site.Web.Requests
		.Where(request => request.Headers.Authorization?.ToString() == $"Bearer {Token}")
		.Select(request => request.RequestUri!.AbsoluteUri);

	[Fact]
	public async Task A_private_file_is_asked_for_as_a_file_at_the_api()
	{
		Site.Answer(Api, request => request.Headers.Accept.ToString() == "application/octet-stream" ? Redirect(Storage) : ReleaseSite.Text("{}"))
			.Answer(Storage, _ => ReleaseSite.File(DataDownload.Valid));

		await _download.AssertDownloaded(Token);
		Assert.Equal([ReleaseSite.Own, Api], AskedWithToken);
	}

	[Theory]
	[InlineData("https://api.github.com:8443/x")]
	[InlineData("https://api.github.com.evil.example/x")]
	[InlineData("https://api.github.com@evil.example/x")]
	[InlineData("https://evil.example/api.github.com")]
	[InlineData("//evil.example/x")]
	public async Task No_other_address_gets_the_token(string elsewhere)
	{
		Site.Answer(Api, _ => Redirect(elsewhere));

		await _download.Run(Token);

		Assert.Contains(new Uri(new Uri(Api), elsewhere).AbsoluteUri, Site.Asked);
		Assert.Equal([ReleaseSite.Own, Api, ReleaseSite.Latest], AskedWithToken);
	}

	[Fact]
	public async Task An_address_without_encryption_is_never_asked()
	{
		const string plain = "http://api.github.com/x";
		Site.Answer(Api, _ => Redirect(plain));

		await _download.AssertRefused(Token);
		Assert.DoesNotContain(plain, Site.Asked);
	}

	[Fact]
	public async Task A_redirect_within_the_api_keeps_the_token()
	{
		var moved = new Uri(new Uri(Api), "/moved").AbsoluteUri;
		Site.Answer(Api, _ => Redirect("/moved")).Answer(moved, _ => ReleaseSite.File(DataDownload.Valid));

		await _download.AssertDownloaded(Token);
		Assert.Contains(moved, AskedWithToken);
	}

	[Fact]
	public async Task Endless_redirects_fail()
	{
		Site.Answer(Api, _ => Redirect(Api));

		await _download.AssertRefused(Token);
	}

	[Theory]
	[InlineData(HttpStatusCode.Unauthorized)]
	[InlineData(HttpStatusCode.Forbidden)]
	public async Task A_refused_token_is_left_out_for_a_public_file(HttpStatusCode refusal)
	{
		Site.Refusal = refusal;

		await _download.AssertDownloaded(Token);
		Assert.Equal([ReleaseSite.Own], AskedWithToken);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("not a token")]
	public async Task Without_a_usable_token_the_public_address_is_used(string? token)
	{
		await _download.AssertDownloaded(token);

		Assert.Equal([ReleaseSite.Own, ReleaseSite.Page(ReleaseSite.Own)], Site.Asked);
		Assert.All(Site.Web.Requests, request => Assert.Null(request.Headers.Authorization));
	}

	private static HttpResponseMessage Redirect(string address)
	{
		var response = ReleaseSite.Status(HttpStatusCode.Found);
		response.Headers.Location = new Uri(address, UriKind.RelativeOrAbsolute);

		return response;
	}
}
