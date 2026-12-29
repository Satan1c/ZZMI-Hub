using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal sealed record ReplacedSlot(string Slot, IEnumerable<string> Resources, IniEntry? Source = null);
