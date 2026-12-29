using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.DhashFilter.Calls;
using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter.Draws;

internal readonly record struct FlowStep(ScopedEntry Line, Reach? Behind);

internal sealed class Flow
{
	private const int MaxLines = 5_000;

	private readonly Graph _graph;
	private readonly List<FlowStep> _steps = [];
	private int _walked;

	private Flow(Graph graph, CallNode root)
	{
		_graph = graph;
		Holder = root.Holder;
		Root = root.Section;
		Own = [.. Root.Walk().Select(line => new FlowStep(line, Behind(TargetOf(Holder, line.Entry))))];
		Expand(root);

		var behind = _steps.Select(step => step.Behind).OfType<Reach>().Distinct().ToList();
		Reached = [.. _steps.Select(step => step.Line).Concat(behind.SelectMany(reach => reach.Lines)).DistinctBy(line => line.Entry)];
		LeadsNowhere = IsCut || behind.Any(reach => reach.LeadsNowhere);
		SetsSlots = Reached.Any(line => TextureKeys.IsSlotFixLine(line.Entry));
		UsesSlotFix = SetsSlots || Reached.Any(line => ZzmiSlotFix.IsSetTextures(line.Entry));
		RestoresEarly = RestoreRuns.ComeEarly(Root, Reached);
	}

	public ModContext Holder { get; }

	public IniSection Root { get; }

	public IReadOnlyList<FlowStep> Own { get; }

	public IReadOnlyList<FlowStep> Steps => _steps;

	public IReadOnlyList<ScopedEntry> Reached { get; }

	public bool LeadsNowhere { get; }

	public bool IsCut { get; private set; }

	public bool SetsSlots { get; }

	public bool UsesSlotFix { get; }

	public bool RestoresEarly { get; }

	public bool RunsPostLinesEarly { get; private set; }

	public static List<Flow> Of(Graph graph, IReadOnlyList<ModContext> group) =>
	[
		.. from mod in @group
		   from root in mod.Ini.Sections
		   where root.Kind.IsCommandList() && root.Kind != IniSectionKind.CommandList
		   select new Flow(graph, new CallNode(mod, root)),
	];

	public bool IsPlaced(int at) => _steps
		.Skip(at + 1)
		.TakeWhile(later => !Draws(later) || Exclude(_steps[at].Line, later.Line))
		.Any(later => Takes(later.Line, _steps[at].Line));

	public bool LeavesHanded(Func<IniEntry, bool> stays) => _steps.Index().Any(step =>
		HandsOver(step.Item, stays) && (MayHandOverLate(step.Item) || !_steps.Skip(step.Index + 1).Any(later => Takes(later.Line, step.Item.Line))));

	public static bool Draws(ScopedEntry line) => line.Entry.Key.StartsWith("draw", StringComparison.OrdinalIgnoreCase);

	public static bool DrawsLater(IReadOnlyList<ScopedEntry> lines) =>
		lines.Any(line => TextureKeys.IsPost(line.Entry) && (Draws(line) || RunsList(line.Entry)))
		&& lines.Any(Draws);

	public static bool Covers(ScopedEntry first, ScopedEntry second) =>
		first.Scope.Count <= second.Scope.Count && first.Scope.SequenceEqual(second.Scope.Take(first.Scope.Count));

	public static bool Exclude(ScopedEntry first, ScopedEntry second)
	{
		var (one, other) = first.Scope.Zip(second.Scope).FirstOrDefault(pair => pair.First != pair.Second);

		return one is not null && ReferenceEquals(one.Block, other.Block);
	}

	private static bool Takes(ScopedEntry run, ScopedEntry line) =>
		ZzmiSlotFix.IsSetTextures(run.Entry) && !TextureKeys.IsPost(run.Entry) && !TextureKeys.IsPost(line.Entry) && Covers(run, line);

	private static bool HandsOver(FlowStep step, Func<IniEntry, bool> stays) => (step.Behind?.Lines ?? [step.Line])
		.Any(line => TextureKeys.IsSlotFixLine(line.Entry) && !IniNodes.IsNull(line.Entry.Value) && stays(line.Entry));

	private static bool MayHandOverLate(FlowStep step) => step.Behind?.Lines
		.Any(line => TextureKeys.IsPost(line.Entry) && (TextureKeys.IsSlotFixLine(line.Entry) || RunsList(line.Entry))) == true;

	private static bool RunsList(IniEntry entry) => entry.Is("run") && !TextureKeys.IsRestore(entry);

	private static bool Draws(FlowStep step) => Draws(step.Line) || step.Behind?.Lines.Any(Draws) == true;

	private void Expand(CallNode root)
	{
		var open = new HashSet<IniSection> { root.Section };
		var lists = new Stack<OpenList>([OpenList.Of(root, [])]);

		while (lists.TryPeek(out var list))
		{
			if (!list.Rest.TryDequeue(out var line))
			{
				open.Remove(lists.Pop().Node.Section);
				continue;
			}

			if (Step(list, line, open) is not { } called)
				continue;

			open.Add(called.Node.Section);
			lists.Push(called);
		}
	}

	private OpenList? Step(OpenList list, ScopedEntry line, HashSet<IniSection> open)
	{
		_walked++;

		var scoped = line with { Scope = [.. list.Outer, .. line.Scope] };
		var target = TargetOf(list.Node.Holder, line.Entry);
		RunsPostLinesEarly |= TextureKeys.IsPre(line.Entry) && Behind(target)?.Lines.Any(IsLateTextureLine) == true;

		if (ListToFollow(line.Entry, target, open) is { } called)
			return OpenList.Of(called, scoped.Scope);

		_steps.Add(new FlowStep(scoped, Behind(target)));
		return null;
	}

	private CallNode? ListToFollow(IniEntry run, CallTarget target, HashSet<IniSection> open)
	{
		if (target.Node is not { } called || !_graph.IsOwnList(called.Section) || TextureKeys.IsPost(run) || open.Contains(called.Section))
			return null;

		if (_walked < MaxLines)
			return called;

		IsCut = true;
		return null;
	}

	private static bool IsLateTextureLine(ScopedEntry line) =>
		TextureKeys.IsPostSlotLine(line.Entry) || (TextureKeys.IsPost(line.Entry) && line.Entry.Is("run"));

	private CallTarget TargetOf(ModContext holder, IniEntry entry) => entry.Is("run") ? _graph.Find(holder, entry) : CallTarget.BuiltIn;

	private Reach? Behind(CallTarget target)
	{
		if (target.IsUnknown)
			return Reach.Unknown;

		return target.Node is { } called ? _graph.ReachOf(called) : null;
	}

	private sealed record OpenList(CallNode Node, IReadOnlyList<BranchScope> Outer, Queue<ScopedEntry> Rest)
	{
		public static OpenList Of(CallNode node, IReadOnlyList<BranchScope> outer) => new(node, outer, new Queue<ScopedEntry>(node.Section.Walk()));
	}
}
