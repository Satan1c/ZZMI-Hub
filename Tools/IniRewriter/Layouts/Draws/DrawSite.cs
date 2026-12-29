using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

internal enum DrawSide
{
	BeforeBinds,
	BeforeDraw,
	AfterDraw,
}

internal sealed partial class DrawSite
{
	private static readonly string[] VertexSlots = ["vb0", "vb1", "vb2"];
	private static readonly string[] Geometry = [.. VertexSlots, "draw"];

	[GeneratedRegex(@"DRAW_TYPE|\$type\b|\bvb\d\s*==", RegexOptions.IgnoreCase)]
	private static partial Regex GuardRegex();

	private DrawSite(
		ScopedEntry draw, List<IniNode> container, IniConditional? guard, IReadOnlyList<BranchScope> toggles, List<ScopedEntry> entries,
		List<ScopedEntry> swaps)
	{
		Draw = draw;
		Container = container;
		Guard = guard;
		Toggles = toggles;
		Entries = entries;
		Swaps = swaps;
	}

	public ScopedEntry Draw { get; }

	public List<IniNode> Container { get; }

	public IniConditional? Guard { get; }

	public IReadOnlyList<BranchScope> Toggles { get; }

	public bool Wrapped => Toggles.Count > 0;

	public IReadOnlyList<ScopedEntry> Entries { get; }

	public IReadOnlyList<ScopedEntry> Swaps { get; }

	public IEnumerable<ScopedEntry> Binds => Entries.Where(e => IsGeometry(e.Entry));

	public IEnumerable<ScopedEntry> Carried => Entries.Where(e =>
		IsGuarded(e) && OverrideKeys.IsSetting(e.Entry.Key) && !e.Entry.Is("handling"));

	public ILookup<DrawSide, IniNode> Commands(bool onlyDraws)
	{
		var guarded = Entries.Where(IsGuarded).Select(e => e.Entry).ToList<IniNode>();
		var lines = Container.SelectMany(node => node == Guard ? guarded : [node]).ToList();
		var beside = onlyDraws ? Container.Where(HasOnlyCommands) : Container.Where(IsAssignment).Concat(Behind());

		return lines.Where(beside.Concat(guarded.Where(HasOnlyCommands)).Contains)
			.ToLookup(node => SideOf(lines.TakeWhile(line => line != node)));
	}

	public List<IniNode> Behind() =>
		Container.SkipWhile(node => node != Guard && node != Draw.Entry).Skip(1)
			.Where(node => !IsAssignment(node) && HasOnlyCommands(node)).ToList();

	public static List<DrawSite>? Find(IniSection section)
	{
		var sites = section.Walk().Where("draw").Select(draw => Of(section, draw)).ToList();
		if (sites.Count == 0 || sites.Any(s => s is null))
			return null;

		return sites.Select(s => s!.Container).Distinct().Count() == sites.Count ? sites.OfType<DrawSite>().ToList() : null;
	}

	private static DrawSite? Of(IniSection section, ScopedEntry draw)
	{
		var scope = draw.Scope;
		var guardAt = scope.ToList().FindIndex(s => IsGuard(s.Branch));
		var wrappers = guardAt < 0 ? scope.Count : guardAt;
		var guards = scope.Skip(wrappers).ToList();
		if (guards.Any(s => !IsGuard(s.Branch)) || HasCommandsForOtherDraws(section, guards))
			return null;

		var guard = guardAt < 0 ? null : scope[guardAt].Block;
		var container = guardAt < 0 ? draw.Container : guardAt == 0 ? section.Body : scope[guardAt - 1].Branch.Body;
		var lines = section.Walk().ToList();
		var entries = lines.Where(e => e.Container == container || IsInside(e, guard, wrappers)).ToList();
		var toggles = scope.Take(wrappers).ToList();
		var swaps = lines.Where(e => IsVertexBind(e) && BranchPaths.Encloses(toggles, e.Scope)).Except(entries).ToList();
		var site = new DrawSite(draw, container, guard, toggles, entries, swaps);

		return site.CarriesSwaps(lines) && !site.DropsToggles(lines) ? site : null;
	}

	public static bool IsCurrent(IniSection section)
	{
		var entries = section.Walk().Where(e => e.IsConditional).ToList();
		return entries.Any(e => e.Entry.Is("draw")) && entries.Any(e => e.Entry.Is("checktextureoverride") || e.Entry.Is("vb1"));
	}

	public static bool IsVertexBind(ScopedEntry line) => VertexSlots.Any(line.Entry.Is);

	public bool Holds(ScopedEntry bind) => Entries.Concat(Swaps).Any(e => e.Entry == bind.Entry);

	public IEnumerable<ScopedEntry> Reaching(IEnumerable<ScopedEntry> lines)
	{
		var guards = Draw.Scope.Skip(Toggles.Count).Select(s => s.Branch).ToList();

		return lines.Where(e => !BranchPaths.Excludes(e.Scope, Draw.Scope))
			.Select(e => e with { Scope = [.. e.Scope.Where(s => !guards.Contains(s.Branch))] });
	}

	public void RemoveMoved(ILookup<DrawSide, IniNode> commands) => Container.RemoveAll(commands.SelectMany(side => side).Contains);

	public void RemoveOld()
	{
		foreach (var swap in Swaps)
			swap.RemoveWithEmptyBlocks();

		foreach (var line in Binds.ToList())
			line.Container.Remove(line.Entry);

		if (Guard is not null)
			Container.Remove(Guard);
	}

	private bool CarriesSwaps(List<ScopedEntry> lines)
	{
		var before = lines.TakeWhile(e => e.Entry != Draw.Entry).ToList();

		return Swaps.All(s => before.Contains(s) && !BufferBinds.IsPost(s.Entry))
			&& Reaching(Swaps).Count() == Swaps.Count
			&& !Reaching(Binds.Concat(Swaps)).Any(e => e.Scope.Any(s => IsGuard(s.Branch)));
	}

	private bool DropsToggles(List<ScopedEntry> lines) =>
		Guard is not null && lines.Any(e => !IsVertexBind(e) && e.Scope.Count > Draw.Scope.Count
			&& BranchPaths.Encloses(Draw.Scope, e.Scope) && !IsGuard(e.Scope[Draw.Scope.Count].Branch));

	private static bool HasCommandsForOtherDraws(IniSection section, List<BranchScope> guards) =>
		section.Walk().Any(e => IsCommand(e.Entry)
			&& e.Scope.Any(s => guards.Any(g => g.Block == s.Block && g.Branch != s.Branch)));

	private static DrawSide SideOf(IEnumerable<IniNode> earlier)
	{
		var entries = earlier.OfType<IniEntry>().ToList();
		if (entries.Any(e => e.Is("draw")))
			return DrawSide.AfterDraw;

		return entries.Any(e => e.Is("vb0")) ? DrawSide.BeforeDraw : DrawSide.BeforeBinds;
	}

	private bool IsGuarded(ScopedEntry entry) => entry.Container != Container;

	private static bool IsInside(ScopedEntry entry, IniConditional? guard, int wrappers) =>
		guard is not null && entry.Scope.Count > wrappers && entry.Scope[wrappers].Block == guard
		&& entry.Scope.Skip(wrappers).All(s => IsGuard(s.Branch));

	private static bool IsAssignment(IniNode node) => node is IniEntry { Modifiers.Count: 0 } entry && entry.Key.StartsWith('$');

	private static bool HasOnlyCommands(IniNode node) => node switch
	{
		IniEntry entry => IsCommand(entry),
		IniConditional block => block.Branches.SelectMany(b => b.Body).All(n => n is IniBlank or IniComment || HasOnlyCommands(n)),
		_ => false,
	};

	private static bool IsCommand(IniEntry entry) => !IsGeometry(entry) && !OverrideKeys.IsSetting(entry.Key);

	internal static bool IsGuard(IniBranch branch) => branch.Condition is { } condition && GuardRegex().IsMatch(condition);

	private static bool IsGeometry(IniEntry entry) =>
		Geometry.Any(entry.Is)
		|| entry.Is("checktextureoverride") && entry.ValueCode.Trim().Equals("ib", StringComparison.OrdinalIgnoreCase);
}
