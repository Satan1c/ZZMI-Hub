using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Skips;

internal static partial class SkipConditions
{
	[GeneratedRegex(@"[$\w\\.-]+")]
	private static partial Regex TokenRegex();

	public static bool HoldEarlier(ModContext mod, IEnumerable<ScopedEntry> skips)
	{
		var read = skips
			.SelectMany(skip => skip.Scope)
			.SelectMany(scope => scope.Block.Branches)
			.SelectMany(branch => TokenRegex().Matches(branch.Condition ?? "").Select(m => m.Value))
			.ToHashSet(StringComparer.OrdinalIgnoreCase);

		return read.Count == 0 || !mod.Analysis.Overrides.SelectMany(info => info.Entries).Any(line => read.Contains(line.Entry.Key));
	}

	public static bool TryShared(IReadOnlyCollection<ScopedEntry> skips, out string? condition)
	{
		condition = null;
		if (skips.Any(skip => skip.Scope is not ([] or [{ Branch.Kind: BranchKind.If }])))
			return false;

		if (skips.Select(skip => skip.Scope is [var scope] ? scope.Branch.Condition?.Trim() : null).Distinct().ToList() is not [var shared])
			return false;

		condition = shared;
		return true;
	}
}
