using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Data.Glow.Checks;

public readonly record struct Finding(int Line, Message Message);
