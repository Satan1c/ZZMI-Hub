using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal sealed class ToggledSlot(ReplacedSlot slot, IniEntry source, List<List<RunStep>> nodes)
{
	private readonly List<List<RunStep>> _lines = [.. nodes.Select(n => n.Where(s => Binds(s, slot.Slot, source)).ToList())];
	private readonly List<List<RunStep>> _changes = Changes(slot.Slot, source, nodes);
	private readonly int _at = Start(slot.Slot, source, nodes);

	public string Slot => slot.Slot;

	public bool IsChanged => _changes.SelectMany(c => c).Any(s => slot.Resources.Count() > 1 || !slot.Resources.Contains(Target(s), StringComparer.OrdinalIgnoreCase));

	public bool IsRegister => SlotTexture.IsRegister(source.Key);

	public int NotBefore(int at) => Range(at, _at).Any(i => _changes[i].Count > 0 || Draws(i)) ? _at : at;

	public int NotAfter(int at) => Range(_at + 1, at).Where(i => IsFixed(i) || Draws(i)).Append(at).First();

	public bool ChangesIn(int at) => at < nodes.Count && _changes[at].Count > 0;

	public bool Fits(int at) => NotBefore(at) == at && NotAfter(at) == at && !LeavesTexture(at)
		&& (BindsOwnRegister || Range(at, nodes.Count).All(i => _changes[i].Count == 0));

	private bool LeavesTexture(int at) => Range(0, at).Where(i => Range(i, at).Any(Draws)).SelectMany(i => _changes[i]).Any(s => IsConvertible(s) && !s.IsConditional);

	private bool BindsOwnRegister => !IsRegister || SlotTexture.SlotOf(slot.Slot) is null || MainSlots.OfRegister(source.Key) == slot.Slot;

	public IEnumerable<IniEntry> Converted(int at)
	{
		var lines = Range(_at, at).Any(i => _changes[i].Count > 0) ? _lines : _changes;

		return Range(0, at).Where(i => !Range(i, at).Any(Draws)).SelectMany(i => lines[i]).Where(IsConvertible).Select(s => (IniEntry)s.Node);
	}

	private static List<List<RunStep>> Changes(string slot, IniEntry source, List<List<RunStep>> nodes)
	{
		var (from, to) = (Start(slot, source, nodes), IndexOf(source, nodes));

		return [.. nodes.Select((n, i) => i >= from && i <= to ? [] : n.Where(s => Binds(s, slot, source)).ToList())];
	}

	private static int Start(string slot, IniEntry source, List<List<RunStep>> nodes)
	{
		var to = IndexOf(source, nodes);
		var from = Range(0, to).LastOrDefault(i => nodes[i].Any(s => Binds(s, slot, source) && !Repeats(s, source)), -1) + 1;

		return nodes.FindIndex(from, n => Repeats(n[0], source));
	}

	private static int IndexOf(IniEntry source, List<List<RunStep>> nodes) => nodes.FindIndex(n => n[0].Node == source);

	private bool IsFixed(int at) => _changes[at].Any(s => !IsConvertible(s));

	private bool IsConvertible(RunStep step) =>
		IsRegister && step is { IsListed: false, Node: IniEntry entry } && entry.Is(source.Key) && SlotTexture.IsUsable(entry.Value);

	private bool Draws(int at) => nodes[at].Any(s => s.Draws);

	private static bool Binds(RunStep step, string slot, IniEntry source) =>
		step.Node is IniEntry entry && !entry.Modifiers.Contains("post", StringComparer.OrdinalIgnoreCase)
		&& (entry.Is(source.Key) && SlotTexture.IsRegister(entry.Key) || TextureLines.Binds(entry, slot));

	private static bool Repeats(RunStep step, IniEntry source) => step.Node is IniEntry entry && (entry == source || TextureLines.Repeats(entry, source));

	private static string Target(RunStep step) => ModAnalysis.ResourceName(((IniEntry)step.Node).ValueCode);

	private static IEnumerable<int> Range(int from, int to) => Enumerable.Range(from, Math.Max(0, to - from));
}
