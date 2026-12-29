using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter.Draws;

internal readonly record struct MissingRuns(IniSection Section, ScopedEntry First, bool LacksSnapshot, bool LacksRestore)
{
	public bool IsAny => LacksSnapshot || LacksRestore;

	public static IniNode TopNodeOf(ScopedEntry line) => line.Scope is [var outermost, ..] ? outermost.Block : line.Entry;
}

internal sealed class SnapshotRuns(Func<IniEntry, bool> becomesFilter, IReadOnlySet<IniSection> readOnly)
{
	public IEnumerable<MissingRuns> MissingFrom(IEnumerable<Flow> flows) => flows
		.Where(flow => NeedsRuns(flow) && !readOnly.Contains(flow.Root))
		.Select(MissingFrom)
		.Where(missing => missing.IsAny);

	public bool IsStuck(Flow flow) => readOnly.Contains(flow.Root) && NeedsRuns(flow) && MissingFrom(flow).IsAny;

	public bool LeavesBound(Flow flow) =>
		(!NeedsRuns(flow) || IsStuck(flow)) && (flow.LeadsNowhere || flow.Reached.Any(line => BindsPlainly(line.Entry)));

	public bool OutlastsDraw(Flow flow) => LeavesBound(flow) && (flow.RestoresEarly || MissingFrom(flow).IsAny);

	public bool Rebinds(FlowStep step) => !TextureKeys.IsPost(step.Line.Entry) && Any(step, BindsPlainly);

	private bool NeedsRuns(Flow flow) =>
		SharedDraws.ActsOnDraws(flow.Root) && !flow.RestoresEarly && flow.Reached.Any(line => IsFilter(line.Entry));

	private MissingRuns MissingFrom(Flow flow)
	{
		var first = flow.Own.First(step => Any(step, IsAboutSlots)).Line;
		var before = flow.Root.Body.TakeWhile(node => node != MissingRuns.TopNodeOf(first)).OfType<IniEntry>();

		return new MissingRuns(
			flow.Root,
			first,
			!before.Any(TextureKeys.IsSnapshot),
			!flow.Reached.Any(line => TextureKeys.IsRestore(line.Entry)));
	}

	private static bool Any(FlowStep step, Func<IniEntry, bool> matches) => step.Behind is { } behind
		? behind.LeadsNowhere || behind.Lines.Any(line => matches(line.Entry))
		: matches(step.Line.Entry);

	private bool IsAboutSlots(IniEntry entry) => IsFilter(entry) || TextureKeys.BindsSlot(entry) || ZzmiSlotFix.IsSetTextures(entry);

	private bool BindsPlainly(IniEntry entry) => TextureKeys.BindsSlot(entry) && !becomesFilter(entry);

	private bool IsFilter(IniEntry entry) => TextureFilters.IsLine(entry) || becomesFilter(entry);
}
