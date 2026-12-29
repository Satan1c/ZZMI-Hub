using System.Collections.Frozen;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.References;

public sealed partial class OverrideRule(FixerIndex? index = null) : IIniRule
{
	private static readonly string[] VertexSlots = ["vb0", "vb1", "vb2"];
	private static readonly FrozenSet<string> DrawMatches = new HashSet<string>(
		["match_first_index", "match_index_count", "match_vertex_count", "match_first_vertex", "match_instance_count", "match_first_instance"],
		StringComparer.OrdinalIgnoreCase)
		.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

	[GeneratedRegex("^[0-9a-fA-F]{8}$")]
	private static partial Regex HashRegex();

	public void Apply(ModContext mod, string step, bool fix)
	{
		foreach (var info in mod.Analysis.Overrides)
		{
			CheckHash(mod, step, info);
			CheckHandling(mod, step, fix, info);
			HoistSettings(mod, step, fix, info);
		}
	}

	private static void CheckHash(ModContext mod, string step, OverrideInfo info)
	{
		var section = info.Section;
		var fuzzy = section.Walk().Any(e => e.Entry.Key.StartsWith("match_", StringComparison.OrdinalIgnoreCase));
		if (info.Hash is null && !fuzzy && section.Setting("filter_index") is null)
			mod.Report.Warning(step, ReportSubject.Of(section), MessageCode.NoHash);
		else if (info.Hash is { } hash && !HashRegex().IsMatch(hash))
			mod.Report.Error(step, ReportSubject.Of(section), MessageCode.HashNotHex, hash);
	}

	private void CheckHandling(ModContext mod, string step, bool fix, OverrideInfo info)
	{
		var section = info.Section;
		var replacesMesh = info.InSlot("ib").Any(b => b.Entry.Section == section && !b.Entry.IsConditional);
		var draws = info.Draws.Any(d => d.Kind != DrawKind.Vertices);
		if (!replacesMesh || !draws || section.Value("handling") is not null || SkippedElsewhere(mod, info) || BlendCoverage.CoversOwned(mod, info))
			return;

		if (!fix || !SteadyDraws.Has(info) || SkipHidesExtraPasses(mod, info))
		{
			mod.Report.Warning(step, ReportSubject.Of(section), MessageCode.DrawsWithoutSkip);
			return;
		}

		if (SkipInBlend(mod, step, info))
			return;

		section.Set("handling", "skip", after: section.Value("match_index_count") is not null ? "match_index_count" : "match_first_index");
		mod.IniEdited(step, ReportSubject.Of(section), MessageCode.Added, "`handling = skip`");
	}

	private static bool SkipHidesExtraPasses(ModContext mod, OverrideInfo info) =>
		info.MatchFirstIndex is null && info.MatchIndexCount is null
		&& !ComponentBlend.IsBlend(info) && BlendOf(mod, info) is null
		&& !HiddenParts.IsHidden(mod, info);

	private static OverrideInfo? BlendOf(ModContext mod, OverrideInfo info) => ComponentBlend.OwnerOf(mod.Analysis.Overrides, info);

	private bool SkipInBlend(ModContext mod, string step, OverrideInfo info)
	{
		if (PartRanges.Has(info.Section) && Known(info).Any())
			return false;

		if (BlendOf(mod, info) is not { } blend || BlendSkips.Add(mod, [blend.Section], null) is not { } taken)
			return false;

		mod.IniEdited(step, ReportSubject.Of(taken), MessageCode.Added, "`handling = skip`");
		return true;
	}

	private static void HoistSettings(ModContext mod, string step, bool fix, OverrideInfo info)
	{
		if (fix)
			HoistedSettings.Apply(mod, step, info.Section);

		foreach (var setting in info.Section.Walk().Where(e => e.IsConditional && OverrideKeys.IsSetting(e.Entry.Key) && !e.Entry.Is("handling")))
			mod.Report.Info(step, ReportSubject.Of(info.Section, setting.Entry), MessageCode.SettingInsideIf, setting.Entry.Key);
	}

	private bool SkippedElsewhere(ModContext mod, OverrideInfo info) =>
		SkippedInRange(mod, info) ||
		ComponentBlend.Of(mod.Analysis.Overrides, info) is { } blend && ComponentBlend.SkipsAlways(blend) ||
		mod.Analysis.Overrides.Any(other =>
			other != info && !MatchesSomeDraws(other.Section) && Skips(other.Section) &&
			(info.Hash is { } hash && hash.Equals(other.Hash, StringComparison.OrdinalIgnoreCase) || BindsVertexBuffers(other)));

	private bool SkippedInRange(ModContext mod, OverrideInfo info) =>
		info.MatchFirstIndex is { } first
		&& BlendHashes(mod, info).Any(blend => BlendCoverage.CoversRange(mod, blend, first, info.MatchIndexCount));

	private IEnumerable<string> BlendHashes(ModContext mod, OverrideInfo info) =>
		Known(info).Select(r => r.Component.Blend).Append(BlendOf(mod, info)?.Hash).OfType<string>();

	private IEnumerable<HashRef> Known(OverrideInfo info) =>
		info.Hash is { } hash && index is not null ? index.Find(hash).Where(r => r.Kind == HashKind.Ib) : [];

	private static bool Skips(IniSection section) => "skip".Equals(section.Value("handling")?.Trim(), StringComparison.OrdinalIgnoreCase);

	private static bool BindsVertexBuffers(OverrideInfo info) => VertexSlots.Any(slot => info.InSlot(slot).Any());

	private static bool MatchesSomeDraws(IniSection section) =>
		section.Walk().Any(e => DrawMatches.Contains(e.Entry.Key));
}
