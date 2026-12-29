using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

public sealed record RestoreOutcome(
	IReadOnlyList<string> Restored,
	IReadOnlyList<LeftFile> Left,
	IReadOnlyList<RejectedEntry> Rejected,
	IReadOnlyList<Message> Unread,
	int UnlistedBackups,
	Message? InstallationFailure)
{
	public bool IsComplete => Unread.Count == 0 && Left.All(left => left.Reason is MessageCode.RestoreFileLeft or MessageCode.LinkedFolderSkipped);
}

public readonly record struct LeftFile(string Path, MessageCode Reason, Message? Cause = null);

public readonly record struct RejectedEntry(string List, string Entry);
