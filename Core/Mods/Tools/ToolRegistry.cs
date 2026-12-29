using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Tools;

public sealed record ToolPreset(string Id, string Summary, IReadOnlyList<string> Chain, IReadOnlyDictionary<string, string>? Defaults = null, bool IsUser = false);

public sealed record ToolChain(IReadOnlyList<ITool> Tools, IReadOnlyDictionary<string, string> Defaults, IReadOnlyList<string> Unknown);

public sealed class ToolRegistry
{
	private readonly List<ITool> _tools = [];
	private readonly List<ToolPreset> _presets = [];

	public IReadOnlyList<ITool> Tools => _tools;

	public IReadOnlyList<ITool> Listed => [.. _tools.Where(t => !t.ChangesFiles), .. _tools.Where(t => t.ChangesFiles)];

	public IReadOnlyList<ToolPreset> Presets => _presets;

	public ToolRegistry Register(ITool tool)
	{
		EnsureFree(tool.Id);
		_tools.Add(tool);
		return this;
	}

	public ToolRegistry Register(ToolPreset preset)
	{
		EnsureFree(preset.Id);
		var unknown = preset.Chain.Where(id => Tool(id) is null && Preset(id) is null).ToList();
		if (unknown.Count > 0)
			throw new MessageException(MessageCode.UnknownTools, string.Join(", ", unknown));

		_presets.Add(preset);
		return this;
	}

	public ITool? Tool(string id) => _tools.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

	public ToolPreset? Preset(string id) => _presets.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

	public IReadOnlyList<ITool> Resolve(string id) =>
		Preset(id) is { } preset ? [.. Expand(preset).Distinct().OrderBy(_tools.IndexOf)]
		: Tool(id) is { } tool ? [tool]
		: [];

	public IReadOnlyDictionary<string, string> DefaultsOf(string id)
	{
		var defaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var preset in Nested(id))
		{
			foreach (var (name, value) in preset.Defaults ?? new Dictionary<string, string>())
				defaults.TryAdd(name, value);
		}

		return defaults;
	}

	public ToolChain Chain(IEnumerable<string> names)
	{
		var ids = names.ToList();
		var defaults = ids
			.SelectMany(DefaultsOf)
			.DistinctBy(d => d.Key, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(StringComparer.OrdinalIgnoreCase);

		return new ToolChain(
			[.. ids
				.SelectMany(Resolve)
				.Distinct()
				.OrderBy(_tools.IndexOf)],
			defaults,
			[.. ids.Where(id => Resolve(id).Count == 0)]);
	}

	private IEnumerable<ITool> Expand(ToolPreset preset) =>
		preset.Chain.SelectMany(id => Preset(id) is { } inner ? Expand(inner) : [Tool(id)!]);

	private IEnumerable<ToolPreset> Nested(string id)
	{
		if (Preset(id) is not { } preset)
			yield break;

		yield return preset;
		foreach (var inner in preset.Chain.SelectMany(Nested))
			yield return inner;
	}

	private void EnsureFree(string id)
	{
		if (Tool(id) is not null || Preset(id) is not null)
			throw new MessageException(MessageCode.NameTaken, id);
	}
}
