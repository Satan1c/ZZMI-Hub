using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.DhashFilter.Calls;
using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter.Draws;

internal sealed class Mates
{
	private readonly Dictionary<Flow, List<Flow>> _onDraw;
	private readonly Dictionary<Flow, List<Flow>> _throughSlotFix;
	private readonly Dictionary<Flow, bool> _metOutside = [];
	private readonly Lazy<List<CallNode>> _outside;
	private readonly Lazy<List<Flow>> _ofMod;
	private readonly Graph _graph;
	private readonly SharedDraws _draws;

	public Mates(Graph graph, SharedDraws draws, IReadOnlyList<Flow> flows)
	{
		(_graph, _draws) = (graph, draws);

		var binding = flows.Where(flow => flow.LeadsNowhere || AffectsTextures(flow.Root, flow.Reached)).ToList();
		var placing = binding.Where(flow => flow.UsesSlotFix).ToList();
		var runs = placing.ToDictionary(flow => flow, SetTexturesRuns);

		_onDraw = binding.ToDictionary(flow => flow, flow => binding.Where(other => other != flow && draws.Share(flow.Root, other.Root)).ToList());
		_throughSlotFix = placing.ToDictionary(
			flow => flow,
			flow => placing.Where(other => other != flow && (draws.Share(flow.Root, other.Root) || runs[flow].Overlaps(runs[other]))).ToList());

		_outside = new Lazy<List<CallNode>>(() => Outside(graph, draws, binding));
		_ofMod = new Lazy<List<Flow>>(() => [.. flows.Concat(OfRelatedMods(graph, flows)).Where(flow => flow.Root.Kind != IniSectionKind.CustomShader)]);
	}

	public IReadOnlyList<Flow> OnDrawOf(Flow flow) => _onDraw.GetValueOrDefault(flow, []);

	public IReadOnlyList<Flow> ThroughSlotFix(Flow flow) => _throughSlotFix.GetValueOrDefault(flow, []);

	public IReadOnlyList<Flow> OfMod => _ofMod.Value;

	public bool MeetsOutside(Flow flow)
	{
		if (!_metOutside.TryGetValue(flow, out var meets))
			_metOutside[flow] = meets = _onDraw.ContainsKey(flow) && _outside.Value.Any(node => Meets(flow, node));

		return meets;
	}

	private static List<CallNode> Outside(Graph graph, SharedDraws draws, List<Flow> flows)
	{
		var holders = flows.Select(flow => flow.Holder).Distinct().ToList();
		var unhashed = graph.OutsideUnhashed().Where(node => holders.Any(holder => RelatedMods.AreRelated(holder, node.Holder)));

		return [.. graph.OutsideOverrides(draws.HashesOf(flows.Select(flow => flow.Root))), .. unhashed];
	}

	private static List<Flow> OfRelatedMods(Graph graph, IReadOnlyList<Flow> flows)
	{
		var holders = flows.Select(flow => flow.Holder).Distinct().ToList();

		return Flow.Of(graph, [.. holders.SelectMany(RelatedMods.Of).Distinct().Except(holders)]);
	}

	private bool Meets(Flow flow, CallNode other) =>
		_draws.Share(flow.Root, other.Section)
		&& _graph.ReachOf(other) is var reach
		&& (reach.LeadsNowhere || AffectsTextures(other.Section, reach.Lines))
		&& CanMeet(flow, other, reach);

	private static bool CanMeet(Flow flow, CallNode other, Reach reach) =>
		RelatedMods.AreRelated(flow.Holder, other.Holder)
		|| (SharedDraws.HashOf(other.Section) is not null && !AreRivals(flow, reach));

	private static bool AreRivals(Flow flow, Reach other) => DrawsItself(flow.Reached) && DrawsItself(other.Lines);

	private static bool DrawsItself(IEnumerable<ScopedEntry> lines) =>
		lines.Any(line => line.Section.Kind != IniSectionKind.CustomShader && (line.Entry.Is("ib") || Flow.Draws(line)));

	private static bool AffectsTextures(IniSection root, IReadOnlyList<ScopedEntry> lines) =>
		lines.Any(line => Binds(line.Entry)) || RestoreRuns.ComeEarly(root, lines) || Flow.DrawsLater(lines);

	private static bool Binds(IniEntry entry) => TextureKeys.IsSlotFixLine(entry) || ZzmiSlotFix.IsSetTextures(entry) || TextureKeys.BindsSlot(entry);

	private static HashSet<IniEntry> SetTexturesRuns(Flow flow) => [.. flow.Reached.Select(line => line.Entry).Where(ZzmiSlotFix.IsSetTextures)];
}
