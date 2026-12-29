namespace ZZMI_Hub.Data.Glow.Layouts;

internal sealed class CollectedLayouts
{
	private readonly Dictionary<GlowTarget, Dictionary<int, string>> _layouts = [];
	private readonly HashSet<GlowTarget> _ambiguous = [];
	private readonly Dictionary<GlowTarget, List<int>> _lines = [];

	public List<UnresolvedGlowName> Unresolved { get; } = [];

	public void Add(GlowTarget target, Dictionary<int, string> slots, int line)
	{
		_lines.TryAdd(target, []);
		_lines[target].Add(line);

		if (_ambiguous.Contains(target))
			return;

		if (!_layouts.TryAdd(target, slots) && !_layouts[target].OrderBy(s => s.Key).SequenceEqual(slots.OrderBy(s => s.Key)))
		{
			_layouts.Remove(target);
			_ambiguous.Add(target);
		}
	}

	public GlowLayouts Done() => new(
		[.. _layouts.OrderBy(layout => layout.Key.Character, StringComparer.Ordinal)
			.ThenBy(layout => layout.Key.Component, StringComparer.Ordinal)
			.ThenBy(layout => layout.Key.Part, StringComparer.Ordinal)
			.Select(layout => new GlowLayout(layout.Key, layout.Value))],
		Unresolved, [.. _ambiguous], _ambiguous.ToDictionary(target => target, target => (IReadOnlyList<int>)_lines[target]));
}
