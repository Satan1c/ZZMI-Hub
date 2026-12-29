using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Output;

internal static class Wording
{
	public static string Sentence(MessageCode code, params object?[] args) => Sentence(Message.Of(code, args));

	public static string Sentence(Message message) => Language.Current.Sentence(message);
}
