using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal sealed class OwnTextures(ModContext mod, IniSection part, List<ReplacedSlot> replaced)
{
	private readonly List<ReplacedSlot> _swapped = [.. replaced.Where(r => r.Source is null)];
	private readonly List<ToggledSlot> _toggled = Toggled(mod, part, replaced);

	public string? FirstSlot => Steps(part.Body).Select(SlotOf).FirstOrDefault(slot => slot is not null);

	public string? Clash(List<Placement> places) => Apart(places).Select(Clash).FirstOrDefault(slot => slot is not null);

	public string? Clash(Placement at)
	{
		var above = Above(at);
		var early = Steps([.. Ahead(above.Before)]);
		var unconditional = Steps(part.Body).Where(s => !IsToggle(s));

		return early.Concat(unconditional).Select(SlotOf).FirstOrDefault(slot => slot is not null) ?? ToggledClash(at, above);
	}

	public List<Placement> Above(List<Placement> places) => [.. Apart(places).Select(Above)];

	public Placement Above(Placement at)
	{
		at = InOrder(at);
		if (!at.AddsRun)
			return at;

		var passed = at.Container.TakeWhile(n => n != at.Before).SkipWhile(n => !Steps([n]).Any(IsOwn)).ToList();
		if (passed.Count == 0 || Steps(passed).Any(ReadsTextures))
			return at;

		return at with { Before = TextureLines.WithComment(at.Container, passed[0]) };
	}

	public List<IniEntry> Convert(Placement at, TextureFamily family)
	{
		var top = TopOf(at);
		var lines = _toggled.SelectMany(t => t.Converted(top).Select(line => (Line: line, t.Slot))).ToList();

		foreach (var (line, slot) in lines)
			(line.Key, line.Value) = (family.SlotKey(slot), "ref " + ModAnalysis.ResourceName(line.ValueCode));

		return [.. lines.Select(l => l.Line)];
	}

	private static List<ToggledSlot> Toggled(ModContext mod, IniSection part, List<ReplacedSlot> replaced)
	{
		if (replaced.All(r => r.Source is null))
			return [];

		var nodes = part.Body.Select(n => RunStep.Of(mod, [n]).ToList()).ToList();

		var bound = replaced.Where(r => r.Source is not null).Select(r => new ToggledSlot(r, r.Source!, nodes)).ToList();

		return bound.Any(t => t.IsChanged || t.IsRegister) ? bound : [];
	}

	private Placement InOrder(Placement at)
	{
		if (_toggled.Count == 0)
			return at;

		var top = TopOf(at);
		var from = _toggled.Max(t => t.NotBefore(top));
		var to = _toggled.Min(t => t.NotAfter(from));

		if (to == top && !MustLeave(at, top) || at.Container != part.Body && !_toggled.All(t => t.IsRegister))
			return at;

		return new Placement(part, part.Body, NodeAt(to), AddsRun: true);
	}

	private IniNode? NodeAt(int at)
	{
		if (at == part.Body.Count)
			return null;

		var node = part.Body[at];

		return replaced.Any(r => r.Source == node) ? node : TextureLines.WithComment(part.Body, node);
	}

	private string? ToggledClash(Placement at, Placement above)
	{
		var top = TopOf(above);
		if (MustLeave(above, top))
			return _toggled[0].Slot;

		if (_toggled.Count > 0 && _swapped.Count > 0 && above.Container != at.Container && IsConditional(at))
			return _swapped[0].Slot;

		return PassesDraw(at, above) ? _toggled[0].Slot : _toggled.FirstOrDefault(t => !t.Fits(top))?.Slot;
	}

	private bool PassesDraw(Placement at, Placement above)
	{
		if (_toggled.Count == 0 || at.Before is not IniEntry skin || !TextureLines.IsSkinRun(skin))
			return false;

		var steps = Steps(part.Body).ToList();
		var from = steps.FindIndex(s => s.Node == at.Before);
		var to = above.Before is null ? steps.Count : steps.FindIndex(s => s.Node == above.Before);

		return steps[Math.Min(from, to)..Math.Max(from, to)].Any(s => s.Draws);
	}

	private bool MustLeave(Placement at, int top) =>
		_toggled.Count > 0 && at.Container != part.Body
		&& (IsConditional(at) || _toggled.Any(t => t.ChangesIn(top)) || Steps([part.Body[top]]).TakeWhile(s => !IsAt(s, at)).Any(s => s.Draws));

	private bool IsConditional(Placement at) => Steps(part.Body).FirstOrDefault(s => IsAt(s, at)) is { IsConditional: true };

	private int TopOf(Placement at)
	{
		if (at.Container == part.Body)
			return at.Before is null ? part.Body.Count : part.Body.IndexOf(at.Before);

		return part.Body.FindIndex(n => Steps([n]).Any(s => IsAt(s, at)));
	}

	private static bool IsAt(RunStep step, Placement at) => step.Node == (at.Before ?? at.Container.LastOrDefault());

	private List<Placement> Apart(List<Placement> places)
	{
		var first = Above(places[0]);

		return [places[0], .. places.Skip(1).Where(p => !BranchScopes.Covers(first.Scope, p.Scope))];
	}

	private IEnumerable<IniNode> Ahead(IniNode? place) => Steps(part.Body).FirstOrDefault(s => s.Node == place)?.Ahead() ?? part.Body;

	private bool IsOwn(RunStep step) => SlotOf(step) is not null;

	private string? SlotOf(RunStep step) =>
		step.Node is IniEntry entry ? _swapped.FirstOrDefault(r => TextureLines.SetsOther(entry, r))?.Slot : null;

	private static bool IsToggle(RunStep step) => step is { IsConditional: true, Node: IniEntry entry } && SlotTexture.IsRegister(entry.Key);

	private static bool ReadsTextures(RunStep step) =>
		step.Draws || step.Node is IniEntry entry
		&& (TextureLines.IsSkinRun(entry) || TextureFamily.All.Any(f => f.IsRun(entry) || f.Writes(entry.Key)));

	private IEnumerable<RunStep> Steps(List<IniNode> body) => RunStep.Of(mod, body);
}
