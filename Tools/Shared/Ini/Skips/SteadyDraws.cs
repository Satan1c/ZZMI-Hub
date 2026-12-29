using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static class SteadyDraws
{
	public static bool Has(OverrideInfo part) =>
		Always([.. part.Draws.Where(draw => draw.Kind != DrawKind.Vertices).Select(draw => draw.Entry.Scope)], 0);

	private static bool Always(List<IReadOnlyList<BranchScope>> scopes, int depth) =>
		scopes.Any(scope => scope.Count == depth)
		|| scopes.GroupBy(scope => scope[depth].Block).Any(block => InEveryBranch(block.Key, [.. block], depth));

	private static bool InEveryBranch(IniConditional block, List<IReadOnlyList<BranchScope>> scopes, int depth) =>
		block.Else is not null
		&& block.Branches.All(branch => Always([.. scopes.Where(scope => scope[depth].Branch == branch)], depth + 1));
}
