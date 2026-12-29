using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Skips;

internal sealed record SkipComponent(string? Blend, IReadOnlyList<PartSnapshot>? Parts, IReadOnlyList<OverrideInfo> Ib, IReadOnlyList<IniSection> Blends)
{
	public PartSnapshot? PartAt(int? firstIndex) => Parts?.FirstOrDefault(p => p.FirstIndex == firstIndex);

	public bool HidesEveryPart() =>
		Parts?.All(part => Ib.Any(info => Skips(info) && Matches(info.Section, part))) == true;

	private static bool Skips(OverrideInfo info) => info.Entries.Any(line => ComponentBlend.IsSkip(line.Entry) && line.Section == info.Section);

	private static bool Matches(IniSection section, PartSnapshot part) =>
		!SkipOnlySections.IsNarrowedBeyondRange(section)
		&& (section.IntSetting("match_first_index") ?? part.FirstIndex) == part.FirstIndex
		&& (section.IntSetting("match_index_count") ?? part.IndexCount) == part.IndexCount;

	public static bool Draws(OverrideInfo info) => info.InSlot("ib").Any() || info.Draws.Count > 0;

	public static bool HasBlendHash(IniSection section, string blend) =>
		blend.Trim().Equals(section.Setting("hash")?.Trim(), StringComparison.OrdinalIgnoreCase);
}
