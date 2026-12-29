using System.Globalization;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

internal sealed class ValueDomain
{
	private readonly HashSet<string> _spoiled = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, SortedSet<double>> _values = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<IniDocument, HashSet<string>> _declared = [];

	public ValueDomain(IEnumerable<IniDocument> documents)
	{
		foreach (var ini in documents)
		{
			var declared = _declared[ini] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var section in ini.Sections)
				Scan(section, declared);
		}
	}

	public IReadOnlyList<double>? Of(IniDocument ini, string name) =>
		ini.Namespace is null && !_spoiled.Contains(name) && _declared[ini].Contains(name) && _values.TryGetValue(name, out var values) && values.Count > 1 ? [.. values] : null;

	private void Scan(IniSection section, HashSet<string> declared)
	{
		var entries = section.Walk().Select(line => line.Entry).ToList();
		var fades = entries.Any(e => !e.Key.StartsWith('$') && e.Key.Contains("transition", StringComparison.OrdinalIgnoreCase));

		foreach (var entry in entries.Where(e => e.Key.StartsWith('$')))
		{
			var name = BodyFacts.NameOf(entry.Key);

			if (fades || Numbers(entry) is not { } numbers)
			{
				_spoiled.Add(name);
				continue;
			}

			if (!_values.TryGetValue(name, out var seen))
				_values[name] = seen = [];

			seen.UnionWith(numbers);

			if (ToggleDomain.Declares(entry))
				declared.Add(name);
		}
	}

	private static List<double>? Numbers(IniEntry entry)
	{
		if (entry.Value is null)
			return ToggleDomain.Declares(entry) ? [0] : null;

		var numbers = new List<double>();

		foreach (var part in entry.ValueCode.TrimEnd().TrimEnd(',').Split(','))
		{
			if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
				return null;

			numbers.Add(number);
		}

		return numbers;
	}
}
