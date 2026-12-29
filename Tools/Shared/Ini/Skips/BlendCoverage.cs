using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static partial class BlendCoverage
{
	[GeneratedRegex(@"draw_type|\d+|==|!=|\|\||&&|[\s()]")]
	private static partial Regex PassTokens();

	[GeneratedRegex(@"\s+")]
	private static partial Regex Spaces();

	public static bool CoversOwned(ModContext mod, OverrideInfo info) =>
		ComponentBlend.OwnerOf(mod.Analysis.Overrides, info) is { } blend
		&& Covers(mod, [blend.Section], IndexBinds(mod, [info.Section]).DefaultIfEmpty([]).SelectMany(bind => DrawsOf(info, bind)));

	public static bool CoversRange(ModContext mod, string blend, int first, int? count) =>
		OfRange(mod, blend, first, count).Any(ComponentBlend.SkipsAlways);

	public static bool SkipsInRange(ModContext mod, string blend, int first, int? count) =>
		OfRange(mod, blend, first, count).Any(info => info.Entries.Any(e => ComponentBlend.IsSkip(e.Entry)));

	private static IEnumerable<OverrideInfo> OfRange(ModContext mod, string blend, int first, int? count) =>
		mod.Analysis.Overrides.Where(info =>
			blend.Trim().Equals(info.Hash?.Trim(), StringComparison.OrdinalIgnoreCase)
			&& !SkipOnlySections.IsNarrowedBeyondRange(info.Section)
			&& (info.MatchFirstIndex ?? first) == first
			&& (count is null || (info.MatchIndexCount ?? count) == count));

	public static bool Covers(ModContext mod, IEnumerable<IniSection> blends, IEnumerable<IniSection> parts, string? condition)
	{
		var outer = Outer(condition);

		return Covers(mod, blends, IndexBinds(mod, parts).Select(bind => bind.Union(outer).ToHashSet()).DefaultIfEmpty(outer));
	}

	private static bool Covers(ModContext mod, IEnumerable<IniSection> blends, IEnumerable<HashSet<string>> draws)
	{
		var skips = blends
			.SelectMany(mod.Analysis.Expand)
			.Where(e => ComponentBlend.IsSkip(e.Entry) && !SkinningPasses.HoldsSkip(e))
			.Select(e => Steps(e.Scope))
			.ToList();

		return draws.All(draw => skips.Any(skip => skip.IsSubsetOf(draw)));
	}

	public static bool DrawsVertices(ModContext mod, IniSection blend, string? condition)
	{
		var outer = Outer(condition);

		return mod.Analysis.Expand(blend).Any(e => DrawCall.From(e) is { Kind: DrawKind.Vertices } && Steps(e.Scope).IsSubsetOf(outer));
	}

	private static IEnumerable<HashSet<string>> IndexBinds(ModContext mod, IEnumerable<IniSection> parts) =>
		parts
			.SelectMany(mod.Analysis.Expand)
			.Where(e => e.Entry.Is("ib") && !IniNodes.IsNull(e.Entry.ValueCode))
			.Select(e => Steps(e.Scope));

	private static IEnumerable<HashSet<string>> DrawsOf(OverrideInfo part, HashSet<string> bind) =>
		part.Draws
			.Where(draw => draw.Kind != DrawKind.Vertices)
			.Select(draw => Steps(draw.Entry.Scope).Union(bind).ToHashSet())
			.DefaultIfEmpty(bind);

	private static HashSet<string> Outer(string? condition) => condition is null ? [] : [Normal(condition)];

	private static HashSet<string> Steps(IReadOnlyList<BranchScope> scope) =>
		scope.Select(Step).OfType<string>().ToHashSet();

	private static string? Step(BranchScope scope)
	{
		var conditions = scope.Block.Branches.TakeWhile(b => b != scope.Branch).Append(scope.Branch).Select(b => Normal(b.Condition)).ToList();

		return conditions.All(IsPass) ? null : string.Join(" ; ", conditions);
	}

	private static bool IsPass(string condition) => condition.Length == 0 || condition.Contains("draw_type") && PassTokens().Replace(condition, "").Length == 0;

	private static string Normal(string? condition) => Spaces().Replace((condition ?? "").Trim(), " ").ToLowerInvariant();
}
