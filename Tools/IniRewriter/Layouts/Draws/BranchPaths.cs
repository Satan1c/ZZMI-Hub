using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

internal static class BranchPaths
{
	public static bool Encloses(IReadOnlyList<BranchScope> outer, IReadOnlyList<BranchScope> inner) => Shared(outer, inner) == outer.Count;

	public static int Shared(IReadOnlyList<BranchScope> left, IReadOnlyList<BranchScope> right) =>
		left.Zip(right).TakeWhile(pair => IsSame(pair.First, pair.Second)).Count();

	public static bool Excludes(IReadOnlyList<BranchScope> left, IReadOnlyList<BranchScope> right)
	{
		var shared = Shared(left, right);

		return shared < left.Count && shared < right.Count
			&& Conditions(left[shared]).Zip(Conditions(right[shared])).All(pair => pair.First == pair.Second);
	}

	private static bool IsSame(BranchScope left, BranchScope right) =>
		left.Branch == right.Branch || Conditions(left).SequenceEqual(Conditions(right));

	private static IEnumerable<string?> Conditions(BranchScope scope) =>
		scope.Block.Branches.Take(scope.Block.Branches.IndexOf(scope.Branch) + 1).Select(b => b.Condition?.Trim());
}
