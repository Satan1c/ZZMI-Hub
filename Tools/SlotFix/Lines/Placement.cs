using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal sealed record Placement(IniSection Home, List<IniNode> Container, IniNode? Before, bool AddsRun)
{
	public IReadOnlyList<BranchScope> Scope { get; init; } = [];
}
