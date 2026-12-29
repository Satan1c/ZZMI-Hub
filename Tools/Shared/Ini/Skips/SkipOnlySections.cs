using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static partial class SkipOnlySections
{
	private const string MatchPriority = "match_priority";

	[GeneratedRegex(@"^\s*[-=*#_~+]{3,}|[-=*#_~+]{3,}\s*$|^[^\p{L}\p{N}]*$")]
	private static partial Regex SeparatorRegex();

	public static bool Is(IniSection section) =>
		section.Kind == IniSectionKind.TextureOverride
		&& section.Body.All(n => n is IniBlank or IniComment || n is IniEntry e && (EffectlessSections.IsMatchKey(e) || ComponentBlend.IsSkip(e)))
		&& section.Body.OfType<IniEntry>().Any(ComponentBlend.IsSkip);

	public static bool OnlyHides(IniSection section) =>
		section.Kind == IniSectionKind.TextureOverride
		&& !section.Body.Any(n => n is IniRawLine)
		&& section.Walk().All(line => EffectlessSections.IsMatchKey(line.Entry) || ComponentBlend.IsSkip(line.Entry))
		&& section.Walk().Any(line => ComponentBlend.IsSkip(line.Entry));

	public static bool IsNarrowed(IniSection section) => NarrowedBy(section).Any();

	public static bool IsNarrowedBeyondRange(IniSection section) =>
		NarrowedBy(section).Any(e => !e.Is("match_first_index") && !e.Is("match_index_count"));

	private static IEnumerable<IniEntry> NarrowedBy(IniSection section) =>
		section.Body.OfType<IniEntry>().Where(e => EffectlessSections.IsMatchKey(e) && !e.Is("hash") && !e.Is(MatchPriority));

	public static bool HasNote(IniSection section)
	{
		var last = section.Body.FindLastIndex(n => n is IniEntry);
		var own = section.Body.Take(last + 1).Concat(section.Body.Skip(last + 1).TakeWhile(n => n is IniComment));

		return section.LeadingComments.Concat(own.OfType<IniComment>()).Any(c => !SeparatorRegex().IsMatch(c.Text));
	}
}
