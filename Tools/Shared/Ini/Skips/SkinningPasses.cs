using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static partial class SkinningPasses
{
	[GeneratedRegex(@"^\s*DRAW_TYPE\s*==\s*1\s*$", RegexOptions.IgnoreCase)]
	private static partial Regex Condition();

	public static bool Is(IniBranch branch) => branch.Condition is { } condition && Condition().IsMatch(condition);

	public static bool HoldsSkip(ScopedEntry line) => ComponentBlend.IsSkip(line.Entry) && line.Scope.Any(scope => Is(scope.Branch));
}
