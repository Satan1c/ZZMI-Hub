using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Swaps;

internal sealed record RegisterSwap(string Register, List<IniNode> Tree);
