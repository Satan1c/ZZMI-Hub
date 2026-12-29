using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.ComponentSplitter;

internal static class BranchKeys
{
	private const string Separator = " / ";

	public static HashSet<string> Of(IEnumerable<BranchScope> scopes) => scopes.Select(Key).ToHashSet();

	public static bool ExcludeEachOther(string one, string other) =>
		one.StartsWith(other + Separator, StringComparison.Ordinal) || other.StartsWith(one + Separator, StringComparison.Ordinal);

	private static string Key(BranchScope scope) =>
		string.Join(Separator, scope.Block.Branches.TakeWhile(b => b != scope.Branch).Append(scope.Branch).Select(b => b.Condition ?? "else"));
}
