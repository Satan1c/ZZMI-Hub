using System.Globalization;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Queries;

public static partial class VariableStates
{
	private const int MaxCycle = 256;

	[GeneratedRegex(@"^\s*-?[0-9]+(?:\.[0-9]+)?\s*$")]
	private static partial Regex NumberRegex();

	[GeneratedRegex(@"^\s*-?[0-9]+(?:\.[0-9]+)?(?:\s*,\s*-?[0-9]+(?:\.[0-9]+)?)+\s*,?\s*$")]
	private static partial Regex CycleRegex();

	[GeneratedRegex(@"\$(?<name>\w+)\s*(?:==|!=)\s*(?<value>-?[0-9]+(?:\.[0-9]+)?)")]
	private static partial Regex ComparisonRegex();

	[GeneratedRegex(@"^\s*(?<total>-?[0-9]+(?:\.[0-9]+)?)\s*-\s*\$(?<name>\w+)\s*$")]
	private static partial Regex FlipRegex();

	[GeneratedRegex(@"^\s*\(\s*\$(?<name>\w+)\s*\+\s*1\s*\)\s*%\s*(?<count>[0-9]+)\s*$")]
	private static partial Regex CycleByOneRegex();

	public static IReadOnlyList<string> Of(IniDocument ini, string variable) => Of(ini.Walk().ToList(), variable);

	public static IReadOnlyList<string> Of(IReadOnlyList<ScopedEntry> lines, string variable) =>
		All(lines).GetValueOrDefault(variable, []);

	public static IReadOnlyDictionary<string, IReadOnlyList<string>> All(IReadOnlyList<ScopedEntry> lines)
	{
		var seen = new Dictionary<string, Seen>(StringComparer.OrdinalIgnoreCase);
		foreach (var line in lines)
		{
			Assigned(line.Entry, seen);
			Compared(line, seen);
		}

		return seen.Select(pair => (pair.Key, States: pair.Value.States())).Where(pair => pair.States.Count > 1)
			.ToDictionary(pair => pair.Key, pair => pair.States, StringComparer.OrdinalIgnoreCase);
	}

	private static void Assigned(IniEntry entry, Dictionary<string, Seen> seen)
	{
		if (!entry.Key.StartsWith('$'))
			return;

		var value = entry.ValueCode;
		if (NumberRegex().IsMatch(value) || CycleRegex().IsMatch(value))
			For(seen, entry.Key).Values.UnionWith(value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Parse));
		else if (Of(FlipRegex(), value, entry.Key) is { } flip)
			For(seen, entry.Key).Flips.Add(Parse(flip.Groups["total"].Value));
		else if (Of(CycleByOneRegex(), value, entry.Key) is { } cycle)
			Cycled(For(seen, entry.Key), cycle.Groups["count"].Value);
	}

	private static void Cycled(Seen seen, string count)
	{
		if (!int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var size) || size > MaxCycle)
			return;

		seen.Values.UnionWith(Enumerable.Range(0, size).Select(i => (double)i));
	}

	private static void Compared(ScopedEntry line, Dictionary<string, Seen> seen)
	{
		var conditions = line.Scope.Select(s => s.Branch.Condition ?? "").Append(line.Entry.ValueCode);
		foreach (var match in conditions.SelectMany(text => ComparisonRegex().Matches(text)))
			For(seen, "$" + match.Groups["name"].Value).Values.Add(Parse(match.Groups["value"].Value));
	}

	private static Seen For(Dictionary<string, Seen> seen, string variable)
	{
		if (!seen.TryGetValue(variable, out var found))
			seen[variable] = found = new Seen();

		return found;
	}

	private static Match? Of(Regex regex, string value, string variable) =>
		regex.Match(value) is { Success: true } match && ("$" + match.Groups["name"].Value).Equals(variable, StringComparison.OrdinalIgnoreCase)
			? match
			: null;

	private static double Parse(string text) => double.Parse(text.Trim(), CultureInfo.InvariantCulture);

	private sealed class Seen
	{
		public SortedSet<double> Values { get; } = [];

		public List<double> Flips { get; } = [];

		public IReadOnlyList<string> States()
		{
			foreach (var total in Flips)
				Values.UnionWith(Values.Select(v => total - v).ToList());

			return [.. Values.Select(v => v.ToString(CultureInfo.InvariantCulture))];
		}
	}
}
