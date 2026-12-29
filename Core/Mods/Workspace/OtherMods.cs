using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal sealed class OtherMods(IReadOnlyList<ModContext> group, IReadOnlySet<string> namespaces, Func<ModContext, string, bool> usesName)
{
	private readonly Dictionary<string, ModContext> _group = group.ToDictionary(mod => mod.IniPath);
	private readonly HashSet<string> _missing = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<(string Ini, string Name), bool> _names = [];

	public bool WereNeeded { get; private set; }

	public IReadOnlySet<string> MissingNamespaces => _missing;

	public IEnumerable<(string Name, bool IsUsed)> NamesAsked => _names.Select(asked => (asked.Key.Name, asked.Value));

	public Exception Needed()
	{
		WereNeeded = true;

		return new InvalidOperationException("The mod needs an answer about other mods.");
	}

	public void RequireNoneIn(string space)
	{
		if (namespaces.Contains(space) && !_group.Values.Any(mod => space.Equals(mod.Namespace, StringComparison.OrdinalIgnoreCase)))
			throw Needed();

		_missing.Add(space);
	}

	public bool Use(ModContext ahead, string name) =>
		_names.TryGetValue((ahead.IniPath, name), out var used) ? used : _names[(ahead.IniPath, name)] = usesName(_group[ahead.IniPath], name);
}
