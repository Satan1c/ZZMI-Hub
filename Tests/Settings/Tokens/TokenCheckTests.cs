using System.Net;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings.Tokens;

[Trait("Area", "Settings")]
public sealed class TokenCheckTests
{
	[Theory]
	[InlineData(HttpStatusCode.OK, null, GitHubTokenStatus.Ok)]
	[InlineData(HttpStatusCode.Unauthorized, null, GitHubTokenStatus.Invalid)]
	[InlineData(HttpStatusCode.Forbidden, null, GitHubTokenStatus.NoAccess)]
	[InlineData(HttpStatusCode.Forbidden, "12", GitHubTokenStatus.NoAccess)]
	[InlineData(HttpStatusCode.Forbidden, "0", GitHubTokenStatus.RateLimited)]
	[InlineData(HttpStatusCode.TooManyRequests, null, GitHubTokenStatus.RateLimited)]
	[InlineData(HttpStatusCode.NotFound, null, GitHubTokenStatus.NoAccess)]
	[InlineData(HttpStatusCode.InternalServerError, null, GitHubTokenStatus.Unreachable)]
	public async Task The_answer_of_github_decides(HttpStatusCode code, string? requestsLeft, GitHubTokenStatus expected) =>
		Assert.Equal(expected, await Check("token", _ => Answer(code, requestsLeft)));

	[Fact]
	public async Task A_token_that_sees_the_repository_but_not_its_releases_has_no_access() =>
		Assert.Equal(GitHubTokenStatus.NoAccess, await Check("token",
			request => Answer(request.RequestUri!.AbsolutePath.EndsWith("/releases") ? HttpStatusCode.Forbidden : HttpStatusCode.OK)));

	[Fact]
	public async Task A_request_to_wait_is_a_limit()
	{
		var wait = Answer(HttpStatusCode.Forbidden, "12");
		wait.Headers.Add("retry-after", "60");

		Assert.Equal(GitHubTokenStatus.RateLimited, await Check("token", _ => wait));
	}

	[Fact]
	public async Task Without_a_connection_github_is_unreachable() =>
		Assert.Equal(GitHubTokenStatus.Unreachable, await Check("token", _ => throw new HttpRequestException("offline")));

	[Fact]
	public async Task A_request_that_takes_too_long_is_unreachable() =>
		Assert.Equal(GitHubTokenStatus.Unreachable, await Check("token", _ => throw new TaskCanceledException("timeout")));

	[Theory]
	[InlineData(null, GitHubTokenStatus.Missing)]
	[InlineData("  ", GitHubTokenStatus.Missing)]
	[InlineData("a b", GitHubTokenStatus.Invalid)]
	public async Task Nothing_is_asked_with_what_cannot_be_a_token(string? token, GitHubTokenStatus expected)
	{
		var web = new FakeWeb(_ => Answer(HttpStatusCode.OK));

		Assert.Equal(expected, await Check(token, web));
		Assert.Empty(web.Requests);
	}

	private static Task<GitHubTokenStatus> Check(string? token, Func<HttpRequestMessage, HttpResponseMessage> answer) =>
		Check(token, new FakeWeb(answer));

	private static Task<GitHubTokenStatus> Check(string? token, FakeWeb web) =>
		GitHubTokenCheck.Check(CheckedRelease.CreateClient(web), "me/hub", token, TestContext.Current.CancellationToken);

	private static HttpResponseMessage Answer(HttpStatusCode code, string? requestsLeft = null)
	{
		var response = new HttpResponseMessage(code);

		if (requestsLeft is not null)
			response.Headers.Add("x-ratelimit-remaining", requestsLeft);

		return response;
	}
}
