using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Identification.Parts;

public static class HiddenParts
{
	private const int SingleTriangle = 3;

	public static bool IsHidden(int indexCount) => indexCount <= SingleTriangle;

	public static bool AllHidden(ModContext mod, IReadOnlyCollection<OverrideInfo> parts) =>
		parts.Count > 0 && parts.All(part => IsHidden(mod, part));

	public static bool IsHidden(ModContext mod, OverrideInfo part)
	{
		var bound = part.InSlot("ib").ToList();

		return bound.Count > 0 && bound.All(b =>
			!b.Entry.IsConditional
			&& b.Entry.Section == part.Section
			&& IndexCounts.Of(mod, b.ResourceName) is { } count
			&& IsHidden(count));
	}
}
