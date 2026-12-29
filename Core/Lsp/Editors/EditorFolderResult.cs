using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors;

public readonly record struct EditorFolderResult(bool Success, Message Message)
{
	public static EditorFolderResult Failed(Message reason) => new(false, reason);
}
