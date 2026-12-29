using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed record ResolvedSection(IniSection Section, IniDocument Document);
