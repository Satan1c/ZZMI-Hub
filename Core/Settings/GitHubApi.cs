using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Settings;

internal static class GitHubApi
{
	public const string OctetStream = "application/octet-stream";
	private const string Host = "api.github.com";
	private const int MaxRedirects = 5;

	private static bool IsApi(Uri uri) =>
		uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.Host.Equals(Host, StringComparison.OrdinalIgnoreCase);

	public static async Task<HttpResponseMessage> Send(
		HttpClient client, Uri uri, string? token, string? accept, CancellationToken cancel,
		HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
	{
		for (var hop = 0; ; hop++)
		{
			if (uri.Scheme != Uri.UriSchemeHttps)
				throw new MessageException(MessageCode.LspNotHttps, uri);

			var response = await client.SendAsync(Request(uri, token, accept), completion, cancel);
			if (hop == MaxRedirects || !IsRedirect(response.StatusCode) || response.Headers.Location is not { } location)
				return response;

			uri = new Uri(uri, location);
			response.Dispose();
		}
	}

	public static void EnsureSuccess(HttpResponseMessage response, string requested)
	{
		if (response.IsSuccessStatusCode)
			return;
		if (response.StatusCode == HttpStatusCode.NotFound)
			response.EnsureSuccessStatusCode();

		throw new MessageException(RateLimited(response) ?? Message.Of(MessageCode.DownloadHttpFailed, requested, (int)response.StatusCode));
	}

	public static bool LimitReached(HttpResponseMessage response) =>
		response.Headers.Contains("retry-after")
		|| response.Headers.TryGetValues("x-ratelimit-remaining", out var values) && values.Contains("0");

	private static Message? RateLimited(HttpResponseMessage response) =>
		response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests
		&& LimitReached(response) && ResetTime(response) is { } reset
			? Message.Of(MessageCode.GitHubRateLimited, reset.ToString("o", CultureInfo.InvariantCulture))
			: null;

	private static DateTimeOffset? ResetTime(HttpResponseMessage response)
	{
		if (response.Headers.RetryAfter?.Delta is { } wait)
			return DateTimeOffset.UtcNow + wait;

		if (response.Headers.TryGetValues("x-ratelimit-reset", out var values)
			&& long.TryParse(values.First(), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
			&& seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
			return DateTimeOffset.FromUnixTimeSeconds(seconds);

		return null;
	}

	private static HttpRequestMessage Request(Uri uri, string? token, string? accept)
	{
		var request = new HttpRequestMessage(HttpMethod.Get, uri);
		if (accept is not null)
			request.Headers.Accept.ParseAdd(accept);

		if (IsApi(uri))
		{
			request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
			if (token is not null)
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
		}

		return request;
	}

	private static bool IsRedirect(HttpStatusCode status) =>
		status is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther
			or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;
}
