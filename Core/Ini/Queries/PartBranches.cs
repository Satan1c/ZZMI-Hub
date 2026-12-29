using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Queries;

public enum PartLocation
{
	TopLevel,
	Branch,
}

public sealed record PartRef(int FirstIndex, int? IndexCount, PartLocation Location);

public sealed class PartBranchResult
{
	private PartBranchResult(IReadOnlyList<PartRef> refs, bool partish, IReadOnlyList<string> nonCanonical)
	{
		Refs = refs;
		Partish = partish;
		NonCanonical = nonCanonical;
	}

	public IReadOnlyList<PartRef> Refs { get; }

	public bool Partish { get; }

	public IReadOnlyList<string> NonCanonical { get; }

	public bool Canonical => !Partish || NonCanonical.Count == 0;

	public static readonly PartBranchResult None = new([], false, []);

	public static PartBranchResult TopLevel(PartRef value) => new([value], false, []);

	public static PartBranchResult Branches(IReadOnlyList<PartRef> refs) => new(refs, true, []);

	public static PartBranchResult Opaque(IReadOnlyList<string> conditions) => new([], true, conditions);
}

public static partial class PartBranches
{
	public const string IndexedPass = "DRAW_TYPE == 2 || DRAW_TYPE == 4";

	public static IniConditional? IndexedPassChain(IniSection section)
	{
		var commands = section.Body.Where(n => n is not (IniBlank or IniComment)
			&& (n is not IniEntry entry || !IsStaticSetting(entry.Key))).ToList();

		return commands is [IniConditional { Branches: [{ Kind: BranchKind.If, Condition: IndexedPass } pass] }]
			&& pass.Body.Where(n => n is not (IniBlank or IniComment)).ToList() is [IniConditional chain]
			&& IsCanonicalChain(chain)
			? chain
			: null;
	}

	public static IEnumerable<IniConditional> TopLevelChains(IniSection section) =>
		IndexedPassChain(section) is { } chain ? [chain] : section.Body.OfType<IniConditional>();

	public static PartBranchResult Of(IniSection section)
	{
		var blocks = TopLevelChains(section).ToList();
		var partConditions = blocks
			.SelectMany(b => b.Branches)
			.Where(b => b.Condition is { } condition && IsPartCondition(condition))
			.Select(b => b.Condition!)
			.ToList();

		if (partConditions.Count == 0)
		{
			var first = section.IntSetting("match_first_index");
			return first is { } value
				? PartBranchResult.TopLevel(new PartRef(value, section.IntSetting("match_index_count"), PartLocation.TopLevel))
				: PartBranchResult.None;
		}

		foreach (var block in blocks.Where(b => b.Branches.Any(x => x.Condition is { } c && IsPartCondition(c))))
		{
			if (!IsCanonicalChain(block))
				return PartBranchResult.Opaque(partConditions);
		}

		var refs = partConditions
			.Select(ParseCanonical)
			.OfType<(int? Count, int First)>()
			.Select(p => new PartRef(p.First, p.Count, PartLocation.Branch))
			.ToList();

		return refs.Count == 0 ? PartBranchResult.None : PartBranchResult.Branches(refs);
	}

	private static bool IsCanonicalChain(IniConditional block) =>
		block.Branches.All(b => b.Kind != BranchKind.Else && b.Condition is { } condition
			&& ParseCanonical(condition) is not null && CommandsOnly(b.Body));

	private static bool CommandsOnly(List<IniNode> body) =>
		body.All(n => n is IniBlank or IniComment || n is IniEntry e && !IsStaticSetting(e.Key));

	private static bool IsStaticSetting(string key) =>
		!string.Equals(key, "handling", StringComparison.OrdinalIgnoreCase) && OverrideKeys.IsSetting(key);

	private static bool IsPartCondition(string condition) => PartOperand().IsMatch(condition);

	private static (int? Count, int First)? ParseCanonical(string condition)
	{
		if (CountFirst().Match(condition) is { Success: true } count
			&& int.TryParse(count.Groups["count"].Value, out var m)
			&& int.TryParse(count.Groups["first"].Value, out var n))
			return (m, n);

		if (FirstOnly().Match(condition) is { Success: true } first
			&& int.TryParse(first.Groups["first"].Value, out var n2))
			return (null, n2);

		return null;
	}

	public static IReadOnlyList<(PartRef Ref, IniBranch Branch)> Branches(IniSection section)
	{
		var pairs = new List<(PartRef, IniBranch)>();
		foreach (var block in TopLevelChains(section))
			foreach (var branch in block.Branches)
				if (branch.Kind != BranchKind.Else && branch.Condition is { } condition && ParseCanonical(condition) is { } part)
					pairs.Add((new PartRef(part.First, part.Count, PartLocation.Branch), branch));

		return pairs;
	}

	public static string Condition(int first, int? count) =>
		count is { } c ? $"index_count == {c} && first_index == {first}" : $"first_index == {first}";

	public static int? FirstIndex(string? condition) =>
		condition is not null && ParseCanonical(condition) is { } part ? part.First : null;

	[GeneratedRegex(@"\bfirst_index\b|\bindex_count\b")]
	private static partial Regex PartOperand();

	[GeneratedRegex(@"^index_count == (?<count>\d+) && first_index == (?<first>\d+)$")]
	private static partial Regex CountFirst();

	[GeneratedRegex(@"^first_index == (?<first>\d+)$")]
	private static partial Regex FirstOnly();
}
