using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Core.Mods.Analysis;

public sealed record ResourceBinding(ScopedEntry Entry, string Slot, string ResourceName, ResourceInfo? Resource)
{
	public bool IsSlot(string slot) => Slot.Equals(slot, StringComparison.OrdinalIgnoreCase);
}
