using ZZMI_Hub.Core.Git;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Packs;

public readonly record struct PackSource(string? Url, Message? Problem = null)
{
	public static PackSource Of(string pack, string? git) => git switch
	{
		null or "" => new PackSource(Url: null),
		_ when GitAddress.IsValid(git) => new PackSource(git),
		_ => new PackSource(null, Message.Of(MessageCode.PackSourceInvalid, pack, GitAddress.Redact(git))),
	};
}
