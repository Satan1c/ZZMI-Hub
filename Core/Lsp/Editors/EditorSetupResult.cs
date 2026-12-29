using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors;

public sealed record EditorSetupResult(
	bool Success, IReadOnlyList<string> Changed, IReadOnlyList<Message> Warnings, Message? Error = null, IReadOnlyList<Message>? Notes = null)
{
	public static EditorSetupResult Failed(Message error) => new(false, [], [], error);
}
