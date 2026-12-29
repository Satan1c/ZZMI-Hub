using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Skips;

internal static class SkipComponents
{
	public static List<SkipComponent> Find(ModContext mod, FixerIndex? index) =>
		[.. index is null ? [] : ByHash(mod, index), .. ByName(mod, index)];

	private static IEnumerable<SkipComponent> ByHash(ModContext mod, FixerIndex index)
	{
		var infos = mod.Analysis.Overrides.ToDictionary(info => info.Section);
		var fingerprint = ModFingerprint.Of(mod, index);

		return fingerprint.Components
			.Select(match => ComponentSections.Find(fingerprint, match, mod))
			.SelectMany(component => component.Ib.GroupBy(component.SourceOf))
			.Select(sections => (Blend: string.IsNullOrEmpty(sections.Key.Blend) ? null : sections.Key.Blend, Sections: sections))
			.Select(x => new SkipComponent(
				x.Blend, x.Sections.Key.Parts, [.. x.Sections.Select(s => infos[s])], x.Blend is null ? [] : WholeBlends(mod, x.Blend)))
			.ToList();
	}

	private static List<IniSection> WholeBlends(ModContext mod, string blend) =>
		[.. mod.Ini.OfKind(IniSectionKind.TextureOverride).Where(s => SkipComponent.HasBlendHash(s, blend) && !PartRanges.Has(s))];

	private static IEnumerable<SkipComponent> ByName(ModContext mod, FixerIndex? index)
	{
		var overrides = mod.Analysis.Overrides;

		return overrides
			.Where(info => info.Hash is { } hash && (index is null || index.Find(hash).Count == 0))
			.Select(info => (Info: info, Blend: ComponentBlend.OwnerOf(overrides, info)))
			.Where(x => x.Blend?.Hash is { } blend && !SkipComponent.HasBlendHash(x.Info.Section, blend) && IsPartOf(x.Info, x.Blend))
			.GroupBy(x => x.Blend!, x => x.Info)
			.Select(parts => new SkipComponent(parts.Key.Hash!, null, [.. parts], [parts.Key.Section]))
			.ToList();
	}

	private static bool IsPartOf(OverrideInfo info, OverrideInfo blend) =>
		info.MatchFirstIndex is not null && ComponentBlend.PartSuffix(blend, info).Trim() is [>= 'A' and <= 'Z'];
}
