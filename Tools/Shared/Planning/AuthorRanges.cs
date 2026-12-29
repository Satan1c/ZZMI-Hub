using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Planning;

internal sealed class AuthorRanges
{
	private static readonly AuthorRanges None = new([], []);

	private AuthorRanges(IReadOnlyList<(IniBranch Branch, MovedCondition Moved)> updates, IReadOnlyList<string> unclear)
	{
		Updates = updates;
		Unclear = unclear;
	}

	public IReadOnlyList<(IniBranch Branch, MovedCondition Moved)> Updates { get; }

	public IReadOnlyList<string> Unclear { get; }

	public static AuthorRanges Of(OverrideMatch match, ComponentSnapshot latest)
	{
		var ranges = new RangeConditions(match.Ref.Component, latest);
		if (!ranges.HaveMoved)
			return None;

		var updates = new List<(IniBranch, MovedCondition)>();
		var unclear = new List<string>();

		foreach (var (branch, condition, isOwn) in Conditions(match))
		{
			if (ranges.Move(condition) is { } moved && (isOwn || moved.Text == condition))
				updates.Add((branch, moved));
			else
				unclear.Add(condition);
		}

		return new AuthorRanges(updates, unclear);
	}

	private static IEnumerable<(IniBranch Branch, string Condition, bool IsOwn)> Conditions(OverrideMatch match)
	{
		var section = match.Override.Section;
		var own = BranchesOf(section.Walk()).ToHashSet();
		var called = BranchesOf(match.Override.Entries.Where(entry => entry.Section != section));

		return own.Union(called)
			.Except(HubBranches(match))
			.Where(branch => branch.Condition is { } condition && RangeConditions.Reads(condition))
			.Select(branch => (branch, branch.Condition!, own.Contains(branch)));
	}

	private static IEnumerable<IniBranch> BranchesOf(IEnumerable<ScopedEntry> entries) =>
		entries.SelectMany(entry => entry.Scope).SelectMany(scope => scope.Block.Branches);

	private static IEnumerable<IniBranch> HubBranches(OverrideMatch match) =>
		ComponentHashUpdate.ReadsPartRanges(match) && match.Override.PartRefs.Any(part => part.Location == PartLocation.Branch)
			? PartBranches.Branches(match.Override.Section).Select(pair => pair.Branch)
			: [];
}
