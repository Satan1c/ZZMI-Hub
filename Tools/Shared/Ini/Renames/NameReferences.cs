using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Ini.Renames;

public sealed class NameReferences
{
	private readonly record struct Text(IniDocument Document, IniSection? Owner, string Value);

	private readonly List<Text> _live = [];
	private readonly List<Text> _commented = [];
	private readonly Dictionary<string, Regex> _patterns = new(StringComparer.OrdinalIgnoreCase);

	public NameReferences(IEnumerable<ModContext> mods, ISet<IniSection> commentedOut)
	{
		foreach (var ini in mods.Select(m => m.Ini))
		{
			foreach (var section in ini.Sections)
				Collect(ini, section, commentedOut.Contains(section));

			AddComments(ini, null, ini.Preamble);
			AddComments(ini, null, ini.Epilogue);
		}
	}

	public bool Live(IniSection section, IniDocument? except = null, ISet<IniSection>? ignoring = null) =>
		Found(_live, section, except, owner => owner is null || ignoring?.Contains(owner) != true);

	public bool LiveFrom(IniSection section, ISet<IniSection> owners) => Found(_live, section, null, owner => owner is not null && owners.Contains(owner));

	public bool InComments(IniSection section) => Found(_commented, section, null, _ => true);

	private void Collect(IniDocument ini, IniSection section, bool commentedOut)
	{
		AddComments(ini, section, section.LeadingComments);

		foreach (var (text, isComment) in Lines(section.Body))
			(isComment || commentedOut ? _commented : _live).Add(new Text(ini, section, text));
	}

	private void AddComments(IniDocument ini, IniSection? owner, IEnumerable<IniNode> nodes)
	{
		foreach (var comment in nodes.OfType<IniComment>())
			_commented.Add(new Text(ini, owner, comment.Text));
	}

	private bool Found(List<Text> texts, IniSection section, IniDocument? except, Func<IniSection?, bool> counts)
	{
		var pattern = PatternOf(section.Name);

		return texts.Any(t => !ReferenceEquals(t.Owner, section) && t.Document != except && counts(t.Owner) && pattern.IsMatch(t.Value));
	}

	private Regex PatternOf(string name)
	{
		if (_patterns.TryGetValue(name, out var cached))
			return cached;

		var (prefix, rest) = IniSectionKinds.Split(name);
		var pattern = $@"(?<![\w.\\]){Regex.Escape(prefix)}(?:\\[^\\\s]+\\)?{Regex.Escape(rest)}(?![\w.\\])";

		return _patterns[name] = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	private static IEnumerable<(string Text, bool IsComment)> Lines(IEnumerable<IniNode> nodes)
	{
		foreach (var node in nodes)
		{
			switch (node)
			{
				case IniComment comment:
					yield return (comment.Text, true);
					break;
				case IniEntry or IniRawLine:
					yield return (node.ToString()!, false);
					break;
				case IniConditional block:
					foreach (var line in Branches(block))
						yield return line;

					break;
			}
		}
	}

	private static IEnumerable<(string Text, bool IsComment)> Branches(IniConditional block)
	{
		foreach (var branch in block.Branches)
		{
			if (branch.Condition is { } condition)
				yield return (condition, false);

			foreach (var line in Lines(branch.Body))
				yield return line;
		}
	}
}
