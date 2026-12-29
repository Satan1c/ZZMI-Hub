using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.SlotFix.Swaps;

internal sealed class TextureLedger
{
	private readonly Dictionary<IniSection, HashSet<string>> _wanted = [];
	private readonly Dictionary<IniSection, HashSet<string>> _done = [];
	private readonly HashSet<IniSection> _failed = [];
	private readonly HashSet<IniSection> _kept = [];
	private readonly HashSet<IniSection> _mentioned = [];
	private readonly HashSet<string> _resources = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _failedResources = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _keptResources = new(StringComparer.OrdinalIgnoreCase);

	public void Expect(ComponentSections component, IniSection section) => Of(_wanted, section).Add(component.Name);

	public void Done(ComponentSections component, IEnumerable<SlotTexture> textures)
	{
		foreach (var texture in textures)
		{
			_resources.Add(texture.Resource);

			if (texture.Override is not null)
				Of(_done, texture.Override).Add(component.Name);
		}
	}

	public void DoneSwaps(ComponentSections component, IEnumerable<SlotSwap> swaps)
	{
		foreach (var swap in swaps)
		{
			_resources.UnionWith(swap.Resources);
			Of(_done, swap.Section).Add(component.Name);
		}
	}

	public void Fail(IEnumerable<IniSection> sections, IEnumerable<string> resources)
	{
		_failed.UnionWith(sections);
		_failedResources.UnionWith(resources);
	}

	public bool AnyFailed(IEnumerable<SlotTexture> textures) => textures.Any(t => t.Override is not null && _failed.Contains(t.Override));

	public bool AnyFailed(IEnumerable<SlotSwap> swaps) => swaps.Any(s => _failed.Contains(s.Section));

	public bool Mention(IniSection section) => _mentioned.Add(section);

	public IEnumerable<IniSection> Finished() =>
		_done.Where(d => !_failed.Contains(d.Key) && _wanted[d.Key].All(d.Value.Contains)).Select(d => d.Key);

	public void Keep(IniSection section, IEnumerable<string> resources)
	{
		_kept.Add(section);
		_keptResources.UnionWith(resources);
	}

	public bool IsKept(IniSection section) => _kept.Contains(section);

	public bool IsConverted(string resource) =>
		!_failedResources.Contains(resource) && !_keptResources.Contains(resource) && _resources.Contains(resource);

	private static T Of<T>(Dictionary<IniSection, T> map, IniSection section) where T : new()
	{
		if (!map.TryGetValue(section, out var value))
			map[section] = value = new T();

		return value;
	}
}
