using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal sealed record ReplacedSkin(ScopedEntry Run, List<IniNode> Body, IReadOnlyList<BranchScope> Scope);
