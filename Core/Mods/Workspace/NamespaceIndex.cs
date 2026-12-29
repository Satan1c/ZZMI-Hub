using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class NamespaceIndex
{
	private readonly Dictionary<string, NamespaceCache> _byName = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<ModContext, NamespaceCache> _byMod = [];
	private readonly Dictionary<Func<NamespaceCache, IEnumerable<string>>, NamespaceKeys> _keys = [];
	private readonly HashSet<string> _resolvedInto = new(StringComparer.OrdinalIgnoreCase);
	private readonly Lazy<IReadOnlyList<NamespaceCache>> _all;
	private readonly OtherMods? _others;

	internal NamespaceIndex(string root, IReadOnlyList<ModContext> mods, OtherMods? others)
	{
		_others = others;
		_all = new Lazy<IReadOnlyList<NamespaceCache>>(() => others is null ? [.. mods.Select(mod => mod.Cache).Distinct()] : throw others.Needed());

		var named = mods
			.Where(mod => mod.Document.Namespace is not null && !ModDiscovery.IsDisabled(root, mod.IniPath))
			.GroupBy(mod => mod.Document.Namespace!, StringComparer.OrdinalIgnoreCase);

		foreach (var group in named)
			Add(group.Key, group.ToList());
	}

	public IReadOnlyList<ModContext> Members(string space)
	{
		_others?.RequireNoneIn(space);

		return _byName.TryGetValue(space, out var cache) ? cache.Members : [];
	}

	internal IReadOnlyList<ModContext> MembersForOutsider(string space)
	{
		_resolvedInto.Add(space);

		return Members(space);
	}

	internal bool WasResolvedInto(string space) => _resolvedInto.Contains(space);

	internal IReadOnlyList<NamespaceCache> All => _all.Value;

	public NamespaceKeys By(Func<NamespaceCache, IEnumerable<string>> keysOf)
	{
		if (!_keys.TryGetValue(keysOf, out var keys))
			_keys[keysOf] = keys = new NamespaceKeys(All, keysOf);

		return keys;
	}

	internal void Outdate(NamespaceCache cache)
	{
		foreach (var keys in _keys.Values)
			keys.Outdate(cache);
	}

	internal NamespaceCache CacheFor(ModContext mod) =>
		_byMod.TryGetValue(mod, out var cache) ? cache : new NamespaceCache(mod.NamespaceGroup);

	private void Add(string space, List<ModContext> members)
	{
		var cache = new NamespaceCache(members);
		_byName[space] = cache;

		foreach (var member in members)
			_byMod[member] = cache;
	}
}
