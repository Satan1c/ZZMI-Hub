using System.Globalization;
using System.Text.RegularExpressions;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal static partial class ModVariables
{
	private const int MostStates = 5000;
	private static readonly double[] OnOff = [0, 1];

	[GeneratedRegex(@"\$(?:[^\s=<>!&|()]*\\)?(?<name>\w+)(?:\s*(?<operator>[=<>!]=?)\s*(?<values>-?[\d.]+(?:\s*,\s*-?[\d.]+)*))?")]
	private static partial Regex UseRegex();

	public static IEnumerable<Dictionary<string, double>> States(params ModSections[] mods)
	{
		var values = Values(mods.SelectMany(m => m.Lines));
		var count = values.Values.Aggregate(1.0, (product, v) => product * v.Count);
		if (count > MostStates)
			throw new InvalidOperationException($"The variables of the case have {count} states, and at most {MostStates} are checked.");

		return values.Aggregate(
			(IEnumerable<Dictionary<string, double>>)[new(StringComparer.OrdinalIgnoreCase)],
			(states, variable) => states.SelectMany(state => variable.Value.Select(value => new Dictionary<string, double>(state, StringComparer.OrdinalIgnoreCase) { [variable.Key] = value })));
	}

	private static Dictionary<string, SortedSet<double>> Values(IEnumerable<string> lines)
	{
		var values = new Dictionary<string, SortedSet<double>>(StringComparer.OrdinalIgnoreCase);

		foreach (var use in lines.SelectMany(line => UseRegex().Matches(line)))
		{
			var name = use.Groups["name"].Value;
			if (!values.TryGetValue(name, out var known))
				values[name] = known = [.. OnOff];

			known.UnionWith(Numbers(use));
		}

		return values;
	}

	private static IEnumerable<double> Numbers(Match use)
	{
		var numbers = use.Groups["values"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(n => double.Parse(n, CultureInfo.InvariantCulture));

		return use.Groups["operator"].Value is ['<' or '>', ..] ? numbers.SelectMany(n => new[] { n - 1, n, n + 1 }) : numbers;
	}
}
