using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class FailedRequestTests : IDisposable
{
	private const string Address = "api.github.com";

	private readonly DataDownload _download = new();

	public static TheoryData<Exception, MessageCode> Failures => new()
	{
		{ new HttpRequestException($"No such host is known. ({Address}:443)"), MessageCode.ServerNotReached },
		{ new HttpRequestException($"Refused by {Address}.", null, HttpStatusCode.BadGateway), MessageCode.ServerRefused },
		{ new HttpIOException(HttpRequestError.ResponseEnded, $"{Address} ended early."), MessageCode.ServerNotReached },
		{ new TaskCanceledException($"{Address} timed out.", new TimeoutException()), MessageCode.ServerNotReached },
	};

	public void Dispose() => _download.Dispose();

	[Theory]
	[MemberData(nameof(Failures))]
	public async Task A_failed_request_is_told_without_the_address(Exception failure, MessageCode expected)
	{
		var reason = await Reason(_ => throw failure);

		Assert.Equal(expected, reason.Code);
		Assert.DoesNotContain(Address, Language.English.Sentence(reason));
	}

	[Fact]
	public async Task A_refused_request_names_what_was_asked_for()
	{
		var reason = await Reason(_ => ReleaseSite.Status(HttpStatusCode.BadGateway));

		Assert.Equal(Message.Of(MessageCode.DownloadHttpFailed, ReleaseSite.Repository, 502), reason);
	}

	private async Task<Message> Reason(Func<HttpRequestMessage, HttpResponseMessage> answer)
	{
		_download.Site.Answer(ReleaseSite.Own, answer).Answer(ReleaseSite.Latest, answer);

		return (await _download.Run()).Message.Cause!;
	}
}
