using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

internal static class Dominance
{
	public static IEnumerable<ScopedEntry> Redundant(IReadOnlyList<ScopedEntry> chain)
	{
		var skips = chain.Where(e => ComponentBlend.IsSkip(e.Entry) && ComponentBlend.IsOverrideOrList(e.Section)).ToList();

		return skips
			.Select((skip, index) => (Skip: skip, Dominated: skips.Take(index).Any(earlier => Covers(earlier.Scope, skip.Scope))))
			.GroupBy(x => x.Skip.Entry)
			.Where(group => group.All(x => x.Dominated))
			.Select(group => group.First().Skip);
	}

	private static bool Covers(IReadOnlyList<BranchScope> earlier, IReadOnlyList<BranchScope> later) =>
		earlier.Count <= later.Count && earlier.Zip(later).All(pair => ReferenceEquals(pair.First.Branch, pair.Second.Branch));
}
