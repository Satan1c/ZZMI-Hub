using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.LodOverrides.Levels;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.LodOverrides.Copies;

internal static class AuthorHiddenParts
{
	public static List<IniSection> In(IniDocument ini, LodSites sites, LodTarget target, int level) =>
		sites.ExistingParts(target)
			.Where(l => sites.LevelOf(l) is null && !AuthorLodSections.IsHubCopyOfAny(ini, l.Section, level))
			.Select(l => l.Section)
			.Where(s => SkipOnlySections.Is(s) && !SkipOnlySections.IsNarrowedBeyondRange(s))
			.ToList();

	public static bool Cover(List<IniSection> hiding, (int First, int? Count) range) =>
		hiding.Any(s =>
			s.IntSetting("match_first_index") == range.First
			&& (s.IntSetting("match_index_count") is not { } count || count == range.Count));

	public static void Empty(IniBranch branch) => branch.Body.RemoveAll(node => !IsSkip(node));

	public static bool IsEmptied(IniBranch branch) => branch.Body.All(IsSkip);

	private static bool IsSkip(IniNode node) => node is IniEntry entry && ComponentBlend.IsSkip(entry);
}
