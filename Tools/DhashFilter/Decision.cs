using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.DhashFilter.Calls;
using ZZMI_Hub.Tools.DhashFilter.Draws;
using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter;

internal sealed class Decision
{
	private readonly Graph _graph;
	private readonly Dictionary<IniEntry, Answer<FilterTarget>> _answers;
	private readonly IReadOnlyList<Flow> _flows;
	private readonly Mates _mates;
	private readonly UnrestoredTextures _unrestored;
	private readonly IReadOnlySet<IniSection> _readOnly;
	private readonly bool _isSingleIni;
	private readonly SnapshotRuns _snapshots;
	private readonly HashSet<Flow> _left = [];

	public Decision(
		Graph graph, IReadOnlyList<Flow> flows, Mates mates, UnrestoredTextures unrestored,
		IReadOnlyDictionary<IniEntry, Answer<FilterTarget>> answers, IReadOnlySet<IniSection> readOnly, bool isSingleIni)
	{
		(_graph, _flows, _mates, _unrestored, _answers, _readOnly, _isSingleIni) = (graph, flows, mates, unrestored, new(answers), readOnly, isSingleIni);
		_snapshots = new SnapshotRuns(Converts, readOnly);
		Hold(_flows.SelectMany(flow => flow.Reached).Where(IsReadOnly), MessageCode.FilterRestNotChosen);

		while (LeaveDoubted(DoubtOf) || HoldHidden() || (LeavesHanded() && LeaveDoubted(DoubtOfLeftOver)))
		{
		}
	}

	public IEnumerable<MissingRuns> MissingRuns => _snapshots.MissingFrom(_flows);

	public IEnumerable<ScopedEntry> FinishedRuns => _flows
		.Where(flow => flow.SetsSlots && !_left.Contains(flow))
		.SelectMany(flow => flow.Reached)
		.Where(line => ZzmiSlotFix.IsSetTextures(line.Entry))
		.DistinctBy(line => line.Entry);

	public Answer<FilterTarget> AnswerTo(IniEntry entry) => _answers[entry];

	private bool Converts(IniEntry entry) => _answers.GetValueOrDefault(entry).Value is not null;

	private bool ConvertsAny(Flow flow) => flow.Steps.Any(step => Converts(step.Line.Entry));

	private bool LeaveDoubted(Func<Flow, MessageCode?> doubtOf)
	{
		var doubted = _flows
			.Where(flow => !_left.Contains(flow))
			.Select(flow => (Flow: flow, Doubt: doubtOf(flow)))
			.Where(x => x.Doubt is not null)
			.ToList();

		foreach (var (flow, doubt) in doubted)
			Leave(flow, doubt!.Value);

		return doubted.Count > 0;
	}

	private void Leave(Flow flow, MessageCode doubt)
	{
		_left.Add(flow);
		Hold(flow.Reached, doubt);
	}

	private void Hold(IEnumerable<ScopedEntry> lines, MessageCode reason)
	{
		foreach (var line in lines.Where(line => Converts(line.Entry)))
			_answers[line.Entry] = Answer<FilterTarget>.Skip(reason);
	}

	private bool HoldHidden()
	{
		var hidden = _answers
			.Where(answer => answer.Value.Value is { } target && _unrestored.Hide(target, _snapshots.OutlastsDraw))
			.Select(answer => answer.Key)
			.ToList();

		foreach (var line in hidden)
			_answers[line] = Answer<FilterTarget>.Skip(MessageCode.FilterOriginalHidden);

		return hidden.Count > 0;
	}

	private MessageCode? DoubtOf(Flow flow)
	{
		if (_isSingleIni && flow.Reached.Any(line => line.Section != flow.Root && IsAboutTextures(line.Entry)))
			return MessageCode.FilterCalledFromOutside;

		if (flow.RestoresEarly)
			return MessageCode.FilterRestoredEarly;

		if (ConvertsAny(flow) && _snapshots.IsStuck(flow))
			return MessageCode.FilterRestNotChosen;

		if (flow.UsesSlotFix && DoubtOfSlotFix(flow) is { } doubt)
			return doubt;

		return ConvertsAny(flow) && (_mates.MeetsOutside(flow) || _mates.OnDrawOf(flow).Any(Disturbs)) ? MessageCode.FilterOrderUnsure : null;
	}

	private MessageCode? DoubtOfSlotFix(Flow flow)
	{
		if (flow.LeadsNowhere)
			return MessageCode.FilterRunUnknown;

		if (_mates.ThroughSlotFix(flow).Any(_left.Contains) || (flow.SetsSlots && flow.Reached.Any(KeepsSlotFix)))
			return MessageCode.FilterSectionHeld;

		return flow.RunsPostLinesEarly || RebindsBeforePlacing(flow) || BindsAroundSlotFix(flow) ? MessageCode.FilterOrderUnsure : null;
	}

	private bool LeavesHanded() =>
		_flows.Any(flow => flow.SetsSlots && !_left.Contains(flow)) && _mates.OfMod.Any(flow => flow.LeavesHanded(entry => !Converts(entry)));

	private static MessageCode? DoubtOfLeftOver(Flow flow) => flow.SetsSlots ? MessageCode.FilterTextureLeftOver : null;

	private bool KeepsSlotFix(ScopedEntry line) =>
		TextureKeys.IsSlotFixLine(line.Entry)
			? !Converts(line.Entry)
			: ZzmiSlotFix.IsSetTextures(line.Entry) && (TextureKeys.IsPost(line.Entry) || IsReadOnly(line) || !_graph.HasKnownCallers(line.Section));

	private bool IsReadOnly(ScopedEntry line) => _readOnly.Contains(line.Section);

	private bool RebindsBeforePlacing(Flow flow)
	{
		var rebinds = new List<ScopedEntry>();

		foreach (var step in flow.Steps)
		{
			if (ZzmiSlotFix.IsSetTextures(step.Line.Entry) && rebinds.Any(line => !Flow.Exclude(line, step.Line)))
				return true;

			if (_snapshots.Rebinds(step))
				rebinds.Add(step.Line);
		}

		return false;
	}

	private bool BindsAroundSlotFix(Flow flow)
	{
		var mates = _mates.OnDrawOf(flow);
		if (mates.Any(mate => mate.Steps.Any(_snapshots.Rebinds)))
			return true;

		var originals = mates.Prepend(flow)
			.SelectMany(member => member.Reached)
			.Where(line => Converts(line.Entry))
			.ToLookup(line => TextureKeys.IsSlotFixLine(line.Entry), line => _answers[line.Entry].Value!.Original);

		return originals[true].Intersect(originals[false]).Any();
	}

	private bool Disturbs(Flow mate) =>
		(mate.UsesSlotFix && _left.Contains(mate)) || mate.RestoresEarly || Flow.DrawsLater(mate.Reached) || _snapshots.LeavesBound(mate);

	private static bool IsAboutTextures(IniEntry entry) => TextureKeys.IsTextureLine(entry) || ZzmiSlotFix.IsSetTextures(entry);
}
