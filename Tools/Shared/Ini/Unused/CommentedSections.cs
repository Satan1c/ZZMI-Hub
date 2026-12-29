using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Shared.Ini.Unused;

public static class CommentedSections
{
	public static bool CanComment(IniSection section) => !section.Body.Any(n => n is IniConditional);

	public static void Apply(IniDocument ini, IEnumerable<IniSection> sections, string note)
	{
		var wanted = sections.ToHashSet();

		foreach (var section in ini.Sections.Where(wanted.Contains).ToList())
		{
			var at = ini.Sections.IndexOf(section);
			var holder = at > 0 ? ini.Sections[at - 1].Body : ini.Preamble;

			ini.Sections.RemoveAt(at);

			var tail = section.Body[IniNodes.TailStart(section.Body)..];
			var runsOn = tail.Count > 0 ? tail[0] is not IniBlank : at < ini.Sections.Count;

			holder.AddRange(CommentsOf(section, note));
			holder.AddRange(runsOn ? [new IniBlank(), .. tail] : tail);
		}
	}

	private static IEnumerable<IniNode> CommentsOf(IniSection section, string note) =>
	[
		Comment(note, section.Line),
		.. section.LeadingComments.Select(Commented),
		Comment($"[{section.Name}]{section.HeaderSuffix}", section.Line),
		.. section.Body.Take(IniNodes.TailStart(section.Body)).Where(n => n is not IniBlank).Select(Commented),
	];

	private static IniNode Commented(IniNode node) => node switch
	{
		IniEntry entry => Comment(entry.Source is { Edited: false } source ? source.Text.Trim() : entry.ToString(), entry.Line),
		IniRawLine raw => Comment(raw.Text.Trim(), raw.Line),
		IniComment comment => Comment(comment.ToString(), comment.Line),
		_ => node,
	};

	private static IniComment Comment(string line, int number) => new(" " + line) { Line = number };
}
