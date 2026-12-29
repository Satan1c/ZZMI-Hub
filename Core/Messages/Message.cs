using System.Globalization;

namespace ZZMI_Hub.Core.Messages;

public sealed record Message(MessageCode Code, IReadOnlyList<string> Args, Message? Cause = null)
{
	public Exception? Exception { get; init; }

	public static Message Of(MessageCode code, params object?[] args) =>
		new(code, [.. args.Select(a => Convert.ToString(a, CultureInfo.InvariantCulture) ?? "")]);

	public static Message From(Exception exception) => exception switch
	{
		MessageException coded => coded.Payload,
		HttpRequestException { StatusCode: { } status } => Of(MessageCode.ServerRefused, (int)status),
		HttpRequestException or HttpIOException or TaskCanceledException { InnerException: TimeoutException } =>
			Of(MessageCode.ServerNotReached, exception.Message),
		_ => Of(MessageCode.SystemError, exception.Message),
	};

	public static Message Describing(Exception exception, MessageCode unexpected = MessageCode.UnexpectedFailure) =>
		exception is MessageException or IOException or UnauthorizedAccessException
			? From(exception)
			: Of(unexpected, ExceptionSummary.Of(exception)) with { Exception = exception };

	public Message Because(Message cause) => this with { Cause = cause };

	public bool Equals(Message? other) =>
		other is not null && Code == other.Code && Args.SequenceEqual(other.Args) && Equals(Cause, other.Cause);

	public override int GetHashCode() => HashCode.Combine(Code, Args.Count, Cause);
}
