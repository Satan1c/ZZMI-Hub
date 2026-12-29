using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

internal sealed partial class SkipCoverage
{
	[GeneratedRegex(@"^[ ._]?(IB|[A-Z])?(\d|[ ._]|LoD|IB|$)")]
	private static partial Regex PartSuffixRegex();

	private readonly IReadOnlyList<OverrideInfo> _overrides;
	private readonly Dictionary<IniSection, ChainCover> _chains;
	private readonly ILookup<string, IniSection> _callers;
	private readonly FixerIndex? _index;

	public SkipCoverage(IReadOnlyList<OverrideInfo> overrides, ILookup<string, IniSection> callers, FixerIndex? index)
	{
		_overrides = overrides;
		_callers = callers;
		_index = index;
		_chains = overrides.ToDictionary(info => info.Section, info => ChainCover.Of(info, HiddenByBlend(info)));
	}

	public bool IsRedundant(ScopedEntry line)
	{
		if (!ComponentBlend.IsSkip(line.Entry) || !ComponentBlend.IsOverrideOrList(line.Section))
			return false;

		return Roots(line.Section).All(root => _chains.TryGetValue(root, out var chain) && chain.Covers(line.Entry));
	}

	public bool IsHidden(OverrideInfo part) => HiddenByBlend(part) || HiddenByWholeBuffer(part);

	private bool HiddenByBlend(OverrideInfo part) =>
		IsPart(part) && ComponentBlend.OwnerOf(_overrides, part) is { } blend
		&& ComponentBlend.SkipsAlways(blend) && IsSameComponent(blend, part);

	private bool IsSameComponent(OverrideInfo blend, OverrideInfo part)
	{
		var blends = Components(blend, HashKind.Blend);
		var parts = Components(part, HashKind.Ib);

		return blends.Count > 0 && parts.Count > 0
			? blends.Overlaps(parts)
			: PartSuffixRegex().IsMatch(ComponentBlend.PartSuffix(blend, part));
	}

	private HashSet<(string Character, string Component)> Components(OverrideInfo info, HashKind kind) =>
		info.Hash is { } hash && _index is not null
			? [.. _index.Find(hash).Where(r => r.Kind == kind).Select(r => (r.Character.Name, r.Component.Name))]
			: [];

	private bool HiddenByWholeBuffer(OverrideInfo part) =>
		SkipOnlySections.IsNarrowed(part.Section)
		&& SameHash(part).Any(other => !SkipOnlySections.IsNarrowed(other.Section) && ComponentBlend.SkipsAlways(other));

	private bool IsPart(OverrideInfo info) =>
		IsIndexed(info)
		|| SameHash(info).Any(IsIndexed)
		|| info.Hash is { } hash && _index?.Find(hash).Any(r => r.Kind == HashKind.Ib) == true;

	private static bool IsIndexed(OverrideInfo info) => info.PartRefs.Count > 0 || info.InSlot("ib").Any();

	private IEnumerable<OverrideInfo> SameHash(OverrideInfo info) =>
		_overrides.Where(other => other != info && info.Hash is { } hash
			&& hash.Trim().Equals(other.Hash?.Trim(), StringComparison.OrdinalIgnoreCase));

	private IEnumerable<IniSection> Roots(IniSection section)
	{
		var seen = new HashSet<IniSection> { section };

		return DepthFirst.Walk([section], reached => Callers(reached).Where(seen.Add)).Where(reached => !Callers(reached).Any());
	}

	private IEnumerable<IniSection> Callers(IniSection section) => section.Kind == IniSectionKind.CommandList ? _callers[section.Name] : [];

	private sealed record ChainCover(bool BlendSkips, HashSet<IniEntry> Dominated)
	{
		public static ChainCover Of(OverrideInfo info, bool blendSkips) =>
			new(blendSkips, Dominance.Redundant(info.Entries).Select(e => e.Entry).ToHashSet());

		public bool Covers(IniEntry entry) => BlendSkips || Dominated.Contains(entry);
	}
}
