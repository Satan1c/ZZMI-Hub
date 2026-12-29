using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.Shared.Identification.Parts;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static class ComponentBlend
{
	private const string Prefix = "TextureOverride";
	private const string Suffix = "Blend";

	public static bool IsSkip(IniEntry entry) =>
		entry.Is("handling") && "skip".Equals(entry.ValueCode.Trim(), StringComparison.OrdinalIgnoreCase);

	public static OverrideInfo? Of(IReadOnlyList<OverrideInfo> overrides, OverrideInfo part) =>
		part.PartRefs.Count == 0 && !part.InSlot("ib").Any() ? null : OwnerOf(overrides, part);

	public static OverrideInfo? OwnerOf(IReadOnlyList<OverrideInfo> overrides, OverrideInfo info)
	{
		if (IsBlend(info))
			return null;

		return overrides
			.Where(IsBlend)
			.Where(blend => info.Section.Name.StartsWith(ComponentName(blend), StringComparison.OrdinalIgnoreCase))
			.MaxBy(blend => blend.Section.Name.Length);
	}

	public static bool SkipsAlways(OverrideInfo blend) =>
		blend.Entries.Any(e => IsSkip(e.Entry) && !e.IsConditional && IsOverrideOrList(e.Section));

	public static bool IsOverrideOrList(IniSection section) =>
		section.Kind is IniSectionKind.TextureOverride or IniSectionKind.CommandList;

	public static bool IsBlend(OverrideInfo info) => HasBlendName(info.Section) && !PartRanges.Has(info.Section);

	public static bool IsBlendOfPart(OverrideInfo info) => HasBlendName(info.Section) && PartRanges.Has(info.Section);

	private static bool HasBlendName(IniSection section) =>
		section.Name.Length > Prefix.Length + Suffix.Length && section.Name.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase);

	public static string ComponentName(OverrideInfo blend) => blend.Section.Name[..^Suffix.Length];

	public static string PartSuffix(OverrideInfo blend, OverrideInfo part) => part.Section.Name[ComponentName(blend).Length..];
}
