using System.Net;

namespace ZZMI_Hub.Core.Settings;

public enum GitHubTokenStatus
{
	Ok,
	Invalid,
	NoAccess,
	RateLimited,
	Unreachable,
	Missing,
}

public static class GitHubTokenCheck
{
	public static async Task<GitHubTokenStatus> Check(
		HttpClient client, string repository, string? token, CancellationToken cancel = default)
	{
		if (string.IsNullOrWhiteSpace(token))
			return GitHubTokenStatus.Missing;
		if (!GitHubToken.IsUsable(token))
			return GitHubTokenStatus.Invalid;

		try
		{
			var repo = await Status(client, $"https://api.github.com/repos/{repository}", token, cancel);

			return repo != GitHubTokenStatus.Ok
				? repo
				: await Status(client, $"https://api.github.com/repos/{repository}/releases?per_page=1", token, cancel);
		}
		catch (Exception exception) when (IsUnreachable(exception, cancel))
		{
			return GitHubTokenStatus.Unreachable;
		}
	}

	private static async Task<GitHubTokenStatus> Status(HttpClient client, string url, string token, CancellationToken cancel)
	{
		using var response = await GitHubApi.Send(client, new Uri(url), token, null, cancel);

		return response.StatusCode switch
		{
			HttpStatusCode.OK => GitHubTokenStatus.Ok,
			HttpStatusCode.Unauthorized => GitHubTokenStatus.Invalid,
			HttpStatusCode.TooManyRequests => GitHubTokenStatus.RateLimited,
			HttpStatusCode.Forbidden => GitHubApi.LimitReached(response) ? GitHubTokenStatus.RateLimited : GitHubTokenStatus.NoAccess,
			HttpStatusCode.NotFound => GitHubTokenStatus.NoAccess,
			_ => GitHubTokenStatus.Unreachable,
		};
	}

	private static bool IsUnreachable(Exception exception, CancellationToken cancel) =>
		exception is HttpRequestException || (exception is OperationCanceledException && !cancel.IsCancellationRequested);
}
