using System.Globalization;
using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class RequestLimitTests : IDisposable
{
	private static readonly DateTimeOffset Reset = new(2026, 11, 30, 19, 38, 53, TimeSpan.Zero);

	private readonly DataDownload _download = new();

	public void Dispose() => _download.Dispose();

	[Theory]
	[InlineData(HttpStatusCode.Forbidden)]
	[InlineData(HttpStatusCode.TooManyRequests)]
	public async Task A_reached_limit_tells_when_it_ends_on_the_local_clock(HttpStatusCode status)
	{
		var reason = await Reason(status, ("X-RateLimit-Remaining", "0"), ("X-RateLimit-Reset", Reset.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)));

		Assert.Equal(MessageCode.GitHubRateLimited, reason.Code);
		Assert.Contains(Reset.ToLocalTime().ToString("g", CultureInfo.CurrentCulture), Language.English.Sentence(reason));
	}

	[Theory]
	[InlineData("Retry-After")]
	[InlineData("Retry-After", "X-RateLimit-Reset")]
	public async Task A_request_to_wait_counts_from_now(params string[] headers)
	{
		var before = DateTimeOffset.UtcNow;

		var reason = await Reason(HttpStatusCode.TooManyRequests, [.. headers.Select(name => (name, "60"))]);

		var ends = DateTimeOffset.Parse(reason.Args.Single(), CultureInfo.InvariantCulture);
		Assert.InRange(ends, before.AddSeconds(60), DateTimeOffset.UtcNow.AddSeconds(60));
	}

	[Theory]
	[InlineData("0", "soon")]
	[InlineData("0", "99999999999999")]
	[InlineData("12", "1796068733")]
	public async Task Any_other_refusal_is_told_with_its_status(string left, string reset)
	{
		var reason = await Reason(HttpStatusCode.Forbidden, ("X-RateLimit-Remaining", left), ("X-RateLimit-Reset", reset));

		Assert.Equal(MessageCode.DownloadHttpFailed, reason.Code);
		Assert.Contains("403", reason.Args);
	}

	[Fact]
	public async Task A_limit_reached_with_a_token_is_not_asked_again_without_it()
	{
		await Reason(HttpStatusCode.Forbidden, ("X-RateLimit-Remaining", "0"));

		Assert.Equal([ReleaseSite.Own, ReleaseSite.Latest], _download.Site.Asked);
	}

	private async Task<Message> Reason(HttpStatusCode status, params (string Name, string Value)[] headers)
	{
		foreach (var release in new[] { ReleaseSite.Own, ReleaseSite.Latest })
			_download.Site.Answer(release, _ => Refuse(status, headers));

		var result = await _download.Run("token");

		Assert.False(result.Succeeded);
		return result.Message.Cause!;
	}

	private static HttpResponseMessage Refuse(HttpStatusCode status, (string Name, string Value)[] headers)
	{
		var response = ReleaseSite.Status(status);
		foreach (var (name, value) in headers)
			response.Headers.Add(name, value);

		return response;
	}
}
