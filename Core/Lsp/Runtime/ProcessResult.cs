using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Runtime;

internal sealed record ProcessResult(int ExitCode, string Output, string Error, Message? Failure = null)
{
	public bool Succeeded => ExitCode == 0;

	public Message Detail => Failure ?? Message.Of(MessageCode.SystemError, (Error.Length > 0 ? Error : Output).Trim());
}
