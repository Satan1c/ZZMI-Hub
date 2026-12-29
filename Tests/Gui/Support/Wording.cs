using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class Wording
{
	public static string Of(MessageCode code, params string[] args) => Message.Of(code, args).Sentence();
}
