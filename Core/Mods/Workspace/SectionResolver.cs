using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class SectionResolver(ModContext owner)
{
	private readonly Dictionary<string, IReadOnlyList<ModContext>> _loaded = new(StringComparer.OrdinalIgnoreCase);
	private bool? _disabled;
	private IReadOnlyList<ModContext>? _group;

	public IReadOnlyList<ModContext> Group => _group ??= [owner, .. Sharing.Where(mod => mod != owner)];

	public IEnumerable<ModContext> LookedUp => _loaded.Values.SelectMany(mods => mods);

	public ModContext Owner(IniSection section) => Group.First(Holds(section));

	public ModContext? Holder(IniSection section) => Group.FirstOrDefault(Holds(section));

	public ResolvedSection? Find(string name)
	{
		name = name.Trim();

		return FirstIn(Sharing, name) ?? FindQualified(name);
	}

	private IReadOnlyList<ModContext> Sharing => owner.Ini.Namespace is null || Disabled ? [owner] : LoadOrder(owner.Ini.Namespace);

	private ResolvedSection? FindQualified(string name)
	{
		if (Unqualify(name) is not { } parts)
			return null;

		var space = parts.Space;
		var candidates = SameSpace(owner, space) ? Sharing : Disabled ? [] : LoadOrder(space);

		return FirstIn(candidates, parts.Name);
	}

	private static ResolvedSection? FirstIn(IEnumerable<ModContext> mods, string name) =>
		mods.Select(mod => In(mod.Ini, name)).FirstOrDefault(found => found is not null);

	internal static (string Space, string Name)? Unqualify(string name)
	{
		var (prefix, rest) = IniSectionKinds.Split(name);
		var last = rest.LastIndexOf('\\');

		return prefix.Length == 0 || !rest.StartsWith('\\') || last <= 0 ? null : (rest[1..last], prefix + rest[(last + 1)..]);
	}

	private IReadOnlyList<ModContext> LoadOrder(string space)
	{
		if (!_loaded.TryGetValue(space, out var loaded))
		{
			var others = MembersOf(space).Where(mod => !IsOwner(mod));
			_loaded[space] = loaded = (SameSpace(owner, space) ? others.Append(owner) : others)
				.OrderBy(mod => mod.IniPath, StringComparer.OrdinalIgnoreCase)
				.ToList();
		}

		return loaded;
	}

	private IEnumerable<ModContext> MembersOf(string space) =>
		SameSpace(owner, space) ? owner.Peers ?? owner.Workspace.Namespaces.Members(space) : owner.Workspace.Namespaces.MembersForOutsider(space);

	private static Func<ModContext, bool> Holds(IniSection section) => mod => mod.Ini.Sections.Contains(section);

	private bool IsOwner(ModContext mod) => mod == owner || mod.IniPath.Equals(owner.IniPath, StringComparison.OrdinalIgnoreCase);

	private bool Disabled => _disabled ??= ModDiscovery.IsDisabled(owner.Workspace.Root, owner.IniPath);

	private static bool SameSpace(ModContext mod, string space) => space.Equals(mod.Ini.Namespace, StringComparison.OrdinalIgnoreCase);

	private static ResolvedSection? In(IniDocument ini, string name) => ini.Find(name) is { } section ? new ResolvedSection(section, ini) : null;
}
