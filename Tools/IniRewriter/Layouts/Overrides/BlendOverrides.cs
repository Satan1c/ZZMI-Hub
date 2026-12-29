using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static class BlendOverrides
{
	public static List<IniSection> Of(LayoutRun run, ComponentSections component)
	{
		var hashes = component.Blend.Concat(component.Position).Select(s => component.SourceOf(s).Blend).Append(component.Source.Blend)
			.Where(h => !string.IsNullOrEmpty(h)).ToList();

		return hashes.Count == 0 ? component.Position : [.. WithHash(run, hashes).Where(s => !PartRanges.Has(s))];
	}

	public static List<IniSection> WithConverted(LayoutRun run, ComponentSections component)
	{
		var hash = component.Source.Blend;

		return [.. component.Blend.Union(string.IsNullOrEmpty(hash) ? [] : WithHash(run, [hash]))];
	}

	private static List<IniSection> WithHash(LayoutRun run, List<string?> hashes) =>
		run.Ini.OfKind(IniSectionKind.TextureOverride)
			.Where(s => hashes.Contains(s.Setting("hash")?.Trim(), StringComparer.OrdinalIgnoreCase)).ToList();
}
