using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

public sealed record InstallResult(
	bool Success, XxmiInstall? Install, Message? Error, IReadOnlyList<Message> Warnings);
