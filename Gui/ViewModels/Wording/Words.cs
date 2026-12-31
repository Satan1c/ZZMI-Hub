using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Gui.ViewModels.Wording;

public static class Words
{
	public static string Of(Message message) => Language.Current.Format(InGui(message));

	public static string Of(ApiMessage message) => Of(message.ToMessage());

	public static string Sentence(this Message message) => Language.Current.Sentence(InGui(message));

	public static string Sentence(this ApiMessage message) => message.ToMessage().Sentence();

	public static string SentenceWithHint(this Message message) =>
		message.Code == MessageCode.NoFixerData ? $"{message.Sentence()} {Message.Of(MessageCode.NoFixerDataGuiHint).Sentence()}" : message.Sentence();

	public static string SentenceWithHint(this ApiMessage message) => message.ToMessage().SentenceWithHint();

	public static IEnumerable<Message> FailureHint(IEnumerable<ApiMessage> messages) =>
		messages.Any(message => message.Code == (int)MessageCode.UnexpectedFailure) ? [Message.Of(MessageCode.UnexpectedFailureHint)] : [];

	public static string Sentence(this Exception exception) => Message.From(exception).Sentence();

	public static string IniFiles(long count) => Plural.Count(count, ".ini file", ".ini files");

	private static Message InGui(Message message) => message.Code switch
	{
		MessageCode.OptionRequired or MessageCode.OptionNeedsValue => message with { Code = MessageCode.OptionNeedsValueInGui },
		MessageCode.OptionNotAChoice => message with { Code = MessageCode.OptionNotAChoiceInGui },
		MessageCode.OptionInvalid => message with { Code = MessageCode.OptionInvalidInGui },
		_ => message,
	};
}
