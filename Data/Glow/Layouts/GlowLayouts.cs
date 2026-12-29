namespace ZZMI_Hub.Data.Glow.Layouts;

public sealed class GlowLayouts : IGlowLayoutSource
{
	public static readonly GlowLayouts Empty = new([], [], []);

	private readonly Dictionary<GlowTarget, GlowLayout> _byTarget;

	public GlowLayouts(
		IReadOnlyList<GlowLayout> layouts, IReadOnlyList<UnresolvedGlowName> unresolved, IReadOnlyList<GlowTarget> ambiguous,
		IReadOnlyDictionary<GlowTarget, IReadOnlyList<int>>? ambiguousLines = null)
	{
		AmbiguousLines = ambiguousLines ?? new Dictionary<GlowTarget, IReadOnlyList<int>>();
		Layouts = layouts;
		Unresolved = unresolved;
		Ambiguous = ambiguous;
		_byTarget = layouts.ToDictionary(layout => layout.Target);
	}

	public IReadOnlyList<GlowLayout> Layouts { get; }

	public IReadOnlyList<UnresolvedGlowName> Unresolved { get; }

	public IReadOnlyList<GlowTarget> Ambiguous { get; }

	public IReadOnlyDictionary<GlowTarget, IReadOnlyList<int>> AmbiguousLines { get; }

	public GlowLayout? Find(string character, string component, string part) =>
		_byTarget.GetValueOrDefault(new GlowTarget(character, component, part))
			?? Find(character, component);

	public GlowLayout? Find(string character, string component) =>
		_byTarget.GetValueOrDefault(new GlowTarget(character, component, null));
}
