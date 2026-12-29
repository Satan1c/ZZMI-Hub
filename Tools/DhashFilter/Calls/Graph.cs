using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter.Calls;

internal sealed class Graph
{
	private readonly ModContext _mod;
	private readonly NamespaceCache _ownCache;
	private readonly IReadOnlyList<NamespaceCache> _all;
	private readonly HashSet<IniSection> _own;
	private readonly HashSet<IniSection> _reassigned;
	private readonly HashSet<IniSection> _unproven;
	private readonly Dictionary<IniSection, Reach> _reaches = [];

	public Graph(ModContext mod)
	{
		_mod = mod;
		_ownCache = mod.NamespaceCache;
		_all = mod.Workspace.ReadNamespaces();
		_own = [.. mod.NamespaceGroup.SelectMany(member => member.Ini.Sections)];

		var uses = UsesOf(_ownCache.Feature(ListUses.Of)).Select(use => (use.Name, use.Assigns, Target: Locate(use.Holder, use.Name))).ToList();
		_reassigned = [.. uses.Where(use => use.Assigns).Select(use => use.Target.Node?.Section).OfType<IniSection>()];

		var lost = uses.Where(use => use.Target.IsUnknown).Select(use => ListNames.Local(use.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);
		var named = uses.Select(use => use.Target.Node?.Section).ToHashSet();
		_unproven = ReachedIn(_own.Where(section => named.Contains(section) || lost.Contains(section.Name) || (mod.Workspace.IsSingleIni && IsOwnList(section))));
	}

	public bool IsOwnList(IniSection section) => section.Kind == IniSectionKind.CommandList && _own.Contains(section);

	public bool HasKnownCallers(IniSection section) => _own.Contains(section) && !_unproven.Contains(section);

	public CallTarget Find(ModContext holder, IniEntry run) =>
		Locate(holder, run.ValueCode) is var target && target.Node is { } node && _reassigned.Contains(node.Section) ? CallTarget.Unknown : target;

	public Reach ReachOf(CallNode start)
	{
		if (!_reaches.TryGetValue(start.Section, out var reach))
			_reaches[start.Section] = reach = Follow([start]);

		return reach;
	}

	private IEnumerable<ListUse> UsesOf(ListUses own)
	{
		var names = _own.Select(section => section.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
		var others = Others(_mod.Workspace.Namespaces.By(ListUses.KeysOf).Find([.. names, ListUses.AssigningKey]))
			.SelectMany(cache => cache.Feature(ListUses.Of).Leaving);

		return [.. own.Unusual, .. own.Leaving, .. others.Where(use => use.Assigns || names.Contains(use.Name) || names.Contains(ListNames.Local(use.Name)))];
	}

	public IEnumerable<CallNode> OutsideOverrides(HashSet<string> hashes) => Others(_all)
		.SelectMany(cache => cache.Feature(OverridesByHash.Of).Nodes)
		.Where(group => hashes.Contains(group.Key))
		.SelectMany(group => group);

	public IEnumerable<CallNode> OutsideUnhashed() => Others(_all).SelectMany(cache => cache.Feature(OverridesByHash.Of).Unhashed);

	private IEnumerable<NamespaceCache> Others(IEnumerable<NamespaceCache> namespaces) => namespaces.Where(cache => cache != _ownCache);

	private HashSet<IniSection> ReachedIn(IEnumerable<IniSection> from) =>
		[.. Follow(from.Select(section => new CallNode(_mod.OwnerOf(section), section))).Sections.Where(_own.Contains)];

	private Reach Follow(IEnumerable<CallNode> from)
	{
		var reached = new HashSet<IniSection>();
		var pending = new Stack<CallNode>(from);
		var leadsNowhere = false;

		while (pending.TryPop(out var next))
		{
			if (!reached.Add(next.Section))
				continue;

			foreach (var run in next.Section.Walk().Where("run"))
			{
				var target = Find(next.Holder, run.Entry);
				leadsNowhere |= target.IsUnknown;
				if (target.Node is { } called)
					pending.Push(called);
			}
		}

		return new Reach(reached, leadsNowhere);
	}

	private CallTarget Locate(ModContext holder, string name)
	{
		name = name.Trim();

		if (holder.ResolveSection(name) is { } found)
			return ZzmiSlotFix.IsItself(found.Document) ? CallTarget.BuiltIn : TargetIn(HolderOf(holder, found.Document), found.Section);

		if (BuiltInRuns.Has(name))
			return CallTarget.BuiltIn;

		return ListNames.ModsWithPathOf(_mod.Workspace, name).ToList() is [var only] && only.Ini.Find(ListNames.Local(name)) is { } section
			? TargetIn(only, section)
			: CallTarget.Unknown;
	}

	private static CallTarget TargetIn(ModContext holder, IniSection section) =>
		section.Kind is IniSectionKind.CommandList or IniSectionKind.CustomShader ? CallTarget.Of(new CallNode(holder, section)) : CallTarget.Unknown;

	private static ModContext HolderOf(ModContext mod, IniDocument document)
	{
		var others = document.Namespace is { } space ? mod.Workspace.Namespaces.Members(space) : [];

		return mod.NamespaceGroup.Concat(others).First(member => member.Ini == document);
	}
}
