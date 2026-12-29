using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class NamespaceCache(IReadOnlyList<ModContext> members)
{
	private readonly Dictionary<Type, object> _features = [];
	private List<OverrideInfo>? _overrides;

	public IReadOnlyList<ModContext> Members { get; } = members;

	public IReadOnlyList<OverrideInfo> Overrides =>
		_overrides ??= Members.SelectMany(member => member.NamespaceAnalysis.Overrides).ToList();

	public T Feature<T>(Func<NamespaceCache, T> create) where T : class
	{
		if (!_features.TryGetValue(typeof(T), out var feature))
			_features[typeof(T)] = feature = create(this);

		return (T)feature;
	}

	internal void TakeOver(NamespaceCache other)
	{
		_overrides = other._overrides;

		foreach (var (type, feature) in other._features)
			_features[type] = feature;
	}

	public void Invalidate()
	{
		_overrides = null;
		_features.Clear();

		foreach (var member in Members)
			member.NamespaceAnalysisStale();
	}
}
