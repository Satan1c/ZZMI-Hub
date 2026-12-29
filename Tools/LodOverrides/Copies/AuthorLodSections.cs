using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.LodOverrides.Copies;

internal static partial class AuthorLodSections
{
	private static readonly HashSet<string> Ignored = new(StringComparer.OrdinalIgnoreCase)
	{
		"hash", "match_first_index", "match_index_count",
	};

	[GeneratedRegex(@"^vb[0-2]$", RegexOptions.IgnoreCase)]
	private static partial Regex VertexBufferRegex();

	public static bool IsHubCopy(IniSection original, IniSection candidate, int level) =>
		IsNumbered(candidate.Name, SectionNames.LodCopy(original.Name, level)) || IsNumbered(candidate.Name, $"{original.Name}LoD{level}");

	public static bool IsHubCopyOfAny(IniDocument ini, IniSection candidate, int level) =>
		ini.Sections.Any(s => s != candidate && IsHubCopy(s, candidate, level));

	public static bool IsVertexBuffer(string key) => VertexBufferRegex().IsMatch(key);

	private static bool IsNumbered(string name, string stem) =>
		name.StartsWith(stem, StringComparison.OrdinalIgnoreCase) && name.Skip(stem.Length).All(char.IsDigit);

	private static bool IsPriorityZero(string key, IniEntry entry) => key == "match_priority" && entry.ValueCode.Trim() == "0";

	public static string? Deviation(IniDocument ini, IniSection author, IniSection original)
	{
		var mine = Normalise(ini, author);
		var theirs = Normalise(ini, original);

		var at = Enumerable.Range(0, Math.Max(mine.Count, theirs.Count))
			.FirstOrDefault(i => i >= mine.Count || i >= theirs.Count || mine[i] != theirs[i], -1);
		if (at < 0)
			return null;

		return at >= mine.Count ? $"it lacks {Describe(theirs[at], baseOwns: true)}"
			: at >= theirs.Count || mine[at].Key != theirs[at].Key ? $"it has {Describe(mine[at], baseOwns: false)}"
			: $"its {mine[at].Key} differs";
	}

	private static string Describe(Line line, bool baseOwns)
	{
		if (line.Key == "if")
			return baseOwns ? "the base's if block" : "an if block";
		if (line.Key.StartsWith("draw", StringComparison.Ordinal))
			return baseOwns ? "the base's draw" : "a draw";

		return baseOwns ? line.Key : $"the extra key {line.Key}";
	}

	private static List<Line> Normalise(IniDocument ini, IniSection section)
	{
		var open = new HashSet<IniSection> { section };

		return [.. DepthFirst.Walk(Steps(ini, section.Body, open), step => step.Inside).Select(step => step.Line).OfType<Line>()];
	}

	private static IEnumerable<Step> Steps(IniDocument ini, List<IniNode> nodes, HashSet<IniSection> open) => nodes.SelectMany(node => node switch
	{
		IniConditional conditional => Branches(ini, conditional, open),
		IniEntry entry => EntrySteps(ini, entry, open),
		_ => [],
	});

	private static IEnumerable<Step> Branches(IniDocument ini, IniConditional conditional, HashSet<IniSection> open)
	{
		foreach (var branch in conditional.Branches)
		{
			var key = branch.Kind == BranchKind.If ? "if" : branch.Kind == BranchKind.ElseIf ? "elseif" : "else";
			yield return new Step(new Line(key, $"{key} {branch.Condition?.Trim().ToLowerInvariant()}"), Steps(ini, branch.Body, open));
		}

		yield return new Step(new Line("endif", "endif"), []);
	}

	private static IEnumerable<Step> EntrySteps(IniDocument ini, IniEntry entry, HashSet<IniSection> open)
	{
		var key = entry.Key.ToLowerInvariant();
		if (Ignored.Contains(key) || IsVertexBuffer(key) || IsPriorityZero(key, entry))
			yield break;

		var value = entry.ValueCode.Trim();
		if (key != "run" || ini.Find(value) is not { } list)
		{
			yield return new Step(new Line(key, $"{key} = {value.ToLowerInvariant()}"), []);
			yield break;
		}

		if (!open.Add(list))
			yield break;

		yield return new Step(null, Steps(ini, list.Body, open));
		open.Remove(list);
	}

	private readonly record struct Step(Line? Line, IEnumerable<Step> Inside);

	private readonly record struct Line(string Key, string Text);
}
