namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class NamespaceKeys
{
	private readonly Func<NamespaceCache, IEnumerable<string>> _keysOf;
	private readonly Dictionary<string, HashSet<NamespaceCache>> _holders = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<NamespaceCache, HashSet<string>> _read = [];
	private readonly HashSet<NamespaceCache> _outdated;

	internal NamespaceKeys(IEnumerable<NamespaceCache> namespaces, Func<NamespaceCache, IEnumerable<string>> keysOf) =>
		(_outdated, _keysOf) = ([.. namespaces], keysOf);

	internal void Outdate(NamespaceCache cache) => _outdated.Add(cache);

	public IReadOnlySet<NamespaceCache> Find(IEnumerable<string> keys)
	{
		foreach (var cache in _outdated)
			Read(cache);

		_outdated.Clear();

		return keys.SelectMany(key => _holders.GetValueOrDefault(key) ?? []).ToHashSet();
	}

	private void Read(NamespaceCache cache)
	{
		foreach (var key in _read.GetValueOrDefault(cache) ?? [])
			_holders[key].Remove(cache);

		var keys = _keysOf(cache).ToHashSet(StringComparer.OrdinalIgnoreCase);
		_read[cache] = keys;

		foreach (var key in keys)
			Holders(key).Add(cache);
	}

	private HashSet<NamespaceCache> Holders(string key) =>
		_holders.TryGetValue(key, out var holders) ? holders : _holders[key] = [];
}
