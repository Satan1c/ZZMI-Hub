using System.Text.Json.Serialization;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Host.Api.Contracts;

public sealed record ApiMessage(int Code, IReadOnlyList<string> Args, ApiMessage? Cause = null)
{
	[JsonIgnore]
	public Exception? Exception { get; init; }

	public static ApiMessage From(Message message) =>
		new((int)message.Code, message.Args, message.Cause is { } cause ? From(cause) : null) { Exception = message.Exception };

	public static IReadOnlyList<ApiMessage> From(IEnumerable<Message> messages) => [.. messages.Select(From)];

	public Message ToMessage() => new((MessageCode)Code, Args, Cause?.ToMessage()) { Exception = Exception };
}
