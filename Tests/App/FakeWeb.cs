namespace ZZMI_Hub.Tests.App;

internal sealed class FakeWeb(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
{
	public List<HttpRequestMessage> Requests { get; } = [];

	protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
	{
		cancel.ThrowIfCancellationRequested();
		Requests.Add(request);

		return Task.FromResult(answer(request));
	}
}
