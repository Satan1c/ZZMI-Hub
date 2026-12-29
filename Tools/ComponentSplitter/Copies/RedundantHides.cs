using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.ComponentSplitter.Copies;

internal static class RedundantHides
{
	public static List<(IniSection Original, IniSection Copy, string? Branch)> Drop(
		SplitContext split, List<(IniSection Original, IniSection Copy, string? Branch)> copies)
	{
		var indexOriginals = split.Overrides.Where(o => o.Ref.Kind == HashKind.Ib).Select(o => o.Override.Section).ToHashSet();
		var covered = copies.Where(c => !IsHide(indexOriginals, c)).Select(RangeOf).ToHashSet();

		return [.. copies.Where(c => !IsHide(indexOriginals, c) || covered.Add(RangeOf(c)))];
	}

	private static bool IsHide(HashSet<IniSection> indexOriginals, (IniSection Original, IniSection Copy, string? Branch) pair) =>
		indexOriginals.Contains(pair.Original) && OverrideCopies.IsHideOnly(pair.Copy);

	private static (string?, string?, string?, string?) RangeOf((IniSection Original, IniSection Copy, string? Branch) copy) =>
		(copy.Copy.Value("hash")?.ToLowerInvariant(), copy.Copy.Value("match_first_index"), copy.Copy.Value("match_index_count"), copy.Branch);
}
