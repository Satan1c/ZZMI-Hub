using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Shared.Ini.Renames;

public static class RenameReferences
{
	public static int Update(IniDocument ini, IReadOnlyDictionary<string, string> renames)
	{
		if (renames.Count == 0)
			return 0;

		var changed = 0;

		// Section names can contain spaces, so a value cannot be split into words.
		var values = NamesRegex(renames, @"(?<!\S)", @"(?!\S)");

		// In an expression, XXMI ends a name at an operator, a parenthesis or the arrow of a member.
		var expressions = NamesRegex(renames, @"(?<![\w.\\-])", @"(?![\w.\\]|-(?!>))");

		foreach (var section in ini.Sections.Where(s => s.Kind is not (IniSectionKind.Include or IniSectionKind.Resource)))
		{
			foreach (var entry in section.Walk().Select(e => e.Entry).ToList())
			{
				var key = Rename(entry, renames);
				var value = RenameValue(entry, entry.Key.StartsWith('$') ? expressions : values, renames);
				changed += key || value ? 1 : 0;
			}

			changed += section.Branches().Count(branch => RenameCondition(branch, expressions, renames));
		}

		return changed;
	}

	private static bool Rename(IniEntry entry, IReadOnlyDictionary<string, string> renames)
	{
		if (!renames.TryGetValue(entry.Key, out var name))
			return false;

		entry.Respell(name);
		return true;
	}

	private static Regex NamesRegex(IReadOnlyDictionary<string, string> renames, string before, string after)
	{
		var names = renames.Keys.OrderByDescending(name => name.Length).Select(Regex.Escape);

		return new Regex($"{before}(?:{string.Join('|', names)}){after}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	private static bool RenameValue(IniEntry entry, Regex names, IReadOnlyDictionary<string, string> renames)
	{
		var found = names.Matches(entry.ValueCode).ToList();

		foreach (var match in Enumerable.Reverse(found))
			entry.ReplaceInValue(match.Index, match.Length, renames[match.Value]);

		return found.Count > 0;
	}

	private static bool RenameCondition(IniBranch branch, Regex names, IReadOnlyDictionary<string, string> renames)
	{
		if (branch.Condition is not { } condition || !names.IsMatch(condition))
			return false;

		branch.Condition = names.Replace(condition, match => renames[match.Value]);
		return true;
	}
}
