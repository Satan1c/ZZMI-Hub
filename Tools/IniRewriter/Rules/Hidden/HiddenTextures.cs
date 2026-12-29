using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;

internal static partial class HiddenTextures
{
	[GeneratedRegex(@"^\s*(?<mesh>[0-9a-f]{8})-(?<count>[0-9]{1,9})-\d+-\w+\.dds", RegexOptions.IgnoreCase)]
	private static partial Regex NoteRegex();

	private readonly record struct Note(string Mesh, int Count);

	public static List<IniSection> Owned(ModContext mod, IEnumerable<IniSection> hidden, IEnumerable<IniSection> shown)
	{
		var hiddenParts = hidden.ToList();
		var shownParts = shown.ToList();

		return [.. mod.Ini.OfKind(IniSectionKind.TextureOverride)
			.Where(section => IsTexture(section) && NoteOf(section) is { } note
				&& hiddenParts.Any(part => Names(part, note)) && !shownParts.Any(part => Names(part, note)))];
	}

	private static bool IsTexture(IniSection section)
	{
		var entries = section.Body.OfType<IniEntry>().ToList();

		return entries.Any(e => e.Is("this"))
			&& !section.Body.Any(n => n is IniConditional or IniRawLine)
			&& entries.All(e => e.Is("this") || OverrideKeys.IsSetting(e.Key));
	}

	private static Note? NoteOf(IniSection section)
	{
		var match = section.Body.OfType<IniComment>().Select(c => NoteRegex().Match(c.Text)).FirstOrDefault(m => m.Success);

		return match is null ? null : new Note(match.Groups["mesh"].Value, int.Parse(match.Groups["count"].Value));
	}

	private static bool Names(IniSection part, Note note) =>
		note.Mesh.Equals(part.Setting("hash"), StringComparison.OrdinalIgnoreCase)
		&& (part.IntSetting("match_index_count") is not { } count || count == note.Count);
}
