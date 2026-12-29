using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Queries;

public sealed record BranchScope(IniConditional Block, IniBranch Branch);

public sealed record ScopedEntry(IniSection Section, IniEntry Entry, IReadOnlyList<BranchScope> Scope, List<IniNode> Container)
{
	public bool IsConditional => Scope.Count > 0;
}
