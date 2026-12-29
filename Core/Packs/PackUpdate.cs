using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Packs;

public enum UpdateState
{
	UpToDate,
	Available,
	Updated,
	Failed,
	NoSource,
}

public readonly record struct PackUpdate(UpdateState State, Message Message);
