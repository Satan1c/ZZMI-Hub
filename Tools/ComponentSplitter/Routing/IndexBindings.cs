using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.ComponentSplitter.Routing;

internal static class IndexBindings
{
	public sealed record Bound(ScopedEntry Buffer, IReadOnlyList<BranchScope> Rest);

	public static List<Bound> Reaching(IEnumerable<ScopedEntry> before, ScopedEntry draw)
	{
		var reaching = new List<Bound>();
		foreach (var ib in before)
		{
			if (Below(ib.Scope, draw.Scope) is not { } rest)
				continue;

			if (rest.Count == 0)
				reaching.Clear();

			reaching.Add(new Bound(ib, rest));
		}

		return reaching;
	}

	private static List<BranchScope>? Below(IReadOnlyList<BranchScope> ib, IReadOnlyList<BranchScope> draw)
	{
		var shared = 0;
		while (shared < ib.Count && shared < draw.Count && ib[shared] == draw[shared])
			shared++;

		var apart = shared < ib.Count && shared < draw.Count && ib[shared].Block == draw[shared].Block;
		return apart ? null : [.. ib.Skip(shared)];
	}
}
