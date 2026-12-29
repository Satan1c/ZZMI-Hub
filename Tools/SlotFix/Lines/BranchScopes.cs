using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class BranchScopes
{
	public static bool Covers(IReadOnlyList<BranchScope> outer, IReadOnlyList<BranchScope> inner) =>
		outer.Count <= inner.Count && outer.SequenceEqual(inner.Take(outer.Count));

	public static bool AreNested(IReadOnlyList<BranchScope> first, IReadOnlyList<BranchScope> second) =>
		Covers(first, second) || Covers(second, first);

	public static bool AreExclusive(IReadOnlyList<BranchScope> first, IReadOnlyList<BranchScope> second) =>
		first.Any(f => second.Any(s => s.Block == f.Block && s.Branch != f.Branch));

	public static bool Always(List<IniNode> body, Func<IniEntry, bool> wanted) => body.Exists(node => node switch
	{
		IniEntry entry => wanted(entry),
		IniConditional { Else: not null } block => block.Branches.TrueForAll(b => Always(b.Body, wanted)),
		_ => false,
	});
}
