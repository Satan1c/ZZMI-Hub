using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Ini;

public sealed record PartDrawSite(IniSection Body, ScopedEntry Via, bool Shared)
{
	public static PartDrawSite? Of(ModContext mod, IniSection part) => HasDraw(part) ? null : Reaching(mod, part, HasDraw);

	public static PartDrawSite? OfBinding(ModContext mod, IniSection part) => Reaching(mod, part, BindsIndexBuffer);

	private static PartDrawSite? Reaching(ModContext mod, IniSection part, Func<IniSection, bool> wanted)
	{
		foreach (var call in part.Walk().Where("run"))
		{
			if (Chain(mod, call.Entry, [part], wanted) is { } chain)
				return new PartDrawSite(chain[^1], call, SharedWithOtherParts(mod, part, chain));
		}

		return null;
	}

	public static List<IniSection> Reached(ModContext mod, IniEntry call, HashSet<IniSection> seen) =>
		[.. DepthFirst.Walk(Unseen(mod, call, seen), list => list.Walk().Where("run").SelectMany(c => Unseen(mod, c.Entry, seen)))];

	public static IEnumerable<ScopedEntry> Reach(ModContext mod, IniSection part)
	{
		var seen = new HashSet<IniSection> { part };
		var lists = part.Walk().Where("run").SelectMany(call => Reached(mod, call.Entry, seen));

		return lists.Prepend(part).SelectMany(section => section.Walk());
	}

	public static List<IniSection> Scope(ModContext mod, IniSection part) =>
		Of(mod, part) is { Shared: false } site ? [part, site.Body] : [part];

	public static IEnumerable<ScopedEntry> Walk(ModContext mod, IniSection part) => Scope(mod, part).SelectMany(s => s.Walk());

	private static List<IniSection>? Chain(ModContext mod, IniEntry call, HashSet<IniSection> seen, Func<IniSection, bool> wanted)
	{
		var links = DepthFirst.Walk(Links(call, null), link => link.List.Walk().Where("run").SelectMany(c => Links(c.Entry, link)));
		if (links.FirstOrDefault(link => wanted(link.List)) is not { } last)
			return null;

		var chain = new List<IniSection>();
		for (var link = last; link is not null; link = link.Caller)
			chain.Add(link.List);

		chain.Reverse();
		return chain;

		IEnumerable<ChainLink> Links(IniEntry entry, ChainLink? caller) => Unseen(mod, entry, seen).Select(list => new ChainLink(list, caller));
	}

	private static IEnumerable<IniSection> Unseen(ModContext mod, IniEntry call, HashSet<IniSection> seen) =>
		ListOf(mod, call) is { } list && seen.Add(list) ? [list] : [];

	public static IniSection? ListOf(ModContext mod, IniEntry call) =>
		call.Is("run") && mod.ResolveSection(call.ValueCode.Trim())?.Section is { Kind: IniSectionKind.CommandList } list ? list : null;

	private static bool HasDraw(IniSection section) => section.Walk().Any(e => IsDraw(e.Entry));

	public static bool IsDraw(IniEntry entry) => entry.Is("drawindexed") || entry.Is("draw");

	private static bool BindsIndexBuffer(IniSection section) => section.Walk().Any(e => e.Entry.Is("ib") && !IniNodes.IsNull(e.Entry.ValueCode));

	public static bool SharedWithOtherParts(ModContext mod, IniSection part, List<IniSection> chain)
	{
		var lists = chain.ToHashSet();
		var names = chain.Select(list => list.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

		return mod.NamespaceGroup.SelectMany(other => other.Ini.Sections).Any(s =>
			s != part && !lists.Contains(s) && s.Walk().Where("run").Any(e => names.Contains(e.Entry.ValueCode.Trim())) && !IsLodOf(s, part));
	}

	public static bool Runs(IniSection section, IniSection list) =>
		section.Walk().Where("run").Any(e => e.Entry.ValueCode.Trim().Equals(list.Name, StringComparison.OrdinalIgnoreCase));

	private static bool IsLodOf(IniSection section, IniSection part) =>
		section.Setting("match_first_index") is { } first && first == part.Setting("match_first_index")
		&& section.Setting("hash") != part.Setting("hash");

	private sealed class ChainLink(IniSection list, ChainLink? caller)
	{
		public IniSection List => list;

		public ChainLink? Caller => caller;
	}
}
