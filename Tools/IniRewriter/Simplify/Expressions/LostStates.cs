using System.Globalization;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.IniRewriter.Menus;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

internal sealed class LostStates
{
	private readonly Dictionary<string, HashSet<double>> _noted = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, HashSet<double>> _assigned = new(StringComparer.OrdinalIgnoreCase);

	public LostStates(IEnumerable<IniDocument> documents)
	{
		foreach (var line in documents.SelectMany(ini => ini.Walk()).Where(line => line.Entry.Key.StartsWith('$')))
		{
			var name = BodyFacts.NameOf(line.Entry.Key);

			Add(_assigned, name, line.Entry.Value is null ? "0" : line.Entry.ValueCode);

			if (ToggleStates.NoteAbove(line) is { } note)
				Add(_noted, name, note.Text);
		}
	}

	public bool Has(string name) => _noted.TryGetValue(name, out var noted) && !noted.IsSubsetOf(_assigned[name]);

	private static void Add(Dictionary<string, HashSet<double>> states, string name, string values)
	{
		if (!states.TryGetValue(name, out var seen))
			states[name] = seen = [];

		foreach (var value in values.Split(','))
		{
			if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var state))
				seen.Add(state);
		}
	}
}
