namespace ZZMI_Hub.Core.Messages;

public sealed class MessageException(Message message) : Exception(Describe(message))
{
	public Message Payload { get; } = message;

	public MessageException(MessageCode code, params object?[] args)
		: this(Messages.Message.Of(code, args))
	{
	}

	private static string Describe(Message message) =>
		$"{message.Code}({string.Join(", ", message.Args)}){(message.Cause is { } cause ? $" ← {Describe(cause)}" : "")}";
}
