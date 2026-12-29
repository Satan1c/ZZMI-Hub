using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static class OverrideNames
{
	public static Dictionary<IniSection, NameWords> Of(ModFingerprint fingerprint) =>
		fingerprint.Overrides
			.DistinctBy(o => o.Override.Section)
			.ToDictionary(o => o.Override.Section, o => Named(o.Component, PartOf(o), Role(o), SpacedRole(o)));

	public static NameWords Named(ComponentMatch component, string? part, IEnumerable<string> role, IEnumerable<string>? spacedRole = null) =>
		NameWords.Of(NameBuilder.Words(component.Character.Name), NameBuilder.Words(component.Component), part, role, spacedRole);

	public static string? Part(OverrideMatch match) => PartClass(match) is { Length: > 0 } letter ? letter : null;

	private static string? PartClass(OverrideMatch match)
	{
		if (match.Ref.Kind == HashKind.Texture)
			return match.Ref.Part?.Class;

		var section = match.Override.Section;
		if (PartBranches.Of(section).Refs.Any(r => r.Location == PartLocation.Branch))
			return null;

		return section.IntSetting("match_first_index") is null ? null : PartLookup.Find(match.Ref.Component, section)?.Class;
	}

	private static string? PartOf(OverrideMatch match) => match.Ref.Kind switch
	{
		HashKind.Position or HashKind.Texcoord or HashKind.Draw => null,
		HashKind.Blend when match.Ref.Component.Parts.Count < 2 => null,
		_ => Part(match),
	};

	private static IEnumerable<string>? SpacedRole(OverrideMatch match) => match.Ref.Kind == HashKind.Draw ? ["Draw"] : null;

	public static IEnumerable<string> Role(OverrideMatch match) => match.Ref.Kind switch
	{
		HashKind.Ib => PartOf(match) is null ? [NameWords.Ib] : [],
		HashKind.Position => ["Position"],
		HashKind.Blend => ["Blend"],
		HashKind.Texcoord => ["Texcoord"],
		HashKind.Draw => ["VertexLimitRaise"],
		_ => [match.Ref.Texture?.Slot ?? "Texture"],
	};
}
