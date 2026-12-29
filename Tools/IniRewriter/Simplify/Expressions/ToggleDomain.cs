using System.Collections.Frozen;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;

internal sealed class ToggleDomain
{
	private static readonly FrozenSet<string> Literals =
		new HashSet<string>(["0", "1", "0.0", "1.0"]).ToFrozenSet(EqualityComparer<string>.Default);

	private readonly HashSet<string> _spoiled = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<IniDocument, HashSet<string>> _declared = [];

	public ToggleDomain(IEnumerable<IniDocument> documents)
	{
		foreach (var ini in documents)
		{
			var declared = _declared[ini] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var section in ini.Sections)
				Scan(section, declared);
		}
	}

	public bool Holds(IniDocument ini, string name) =>
		ini.Namespace is null && !_spoiled.Contains(name) && _declared[ini].Contains(name);

	private void Scan(IniSection section, HashSet<string> declared)
	{
		var entries = section.Walk().Select(line => line.Entry).ToList();
		var fades = entries.Any(e => !e.Key.StartsWith('$') && e.Key.Contains("transition", StringComparison.OrdinalIgnoreCase));

		foreach (var entry in entries.Where(e => e.Key.StartsWith('$')))
		{
			var name = BodyFacts.NameOf(entry.Key);

			if (fades || !IsBinary(entry))
				_spoiled.Add(name);
			else if (Declares(entry))
				declared.Add(name);
		}
	}

	private static bool IsBinary(IniEntry entry) =>
		(entry.Value is null && Declares(entry)) || entry.ValueCode.TrimEnd().TrimEnd(',').Split(',').All(v => Literals.Contains(v.Trim()));

	internal static bool Declares(IniEntry entry) =>
		!entry.Key.Contains('\\') && entry.Modifiers.Contains("global", StringComparer.OrdinalIgnoreCase);
}
