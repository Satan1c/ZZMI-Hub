using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator;

internal sealed class TextureTable
{
	private readonly SortedDictionary<string, SortedDictionary<string, TextureTraits>> _components = new(StringComparer.Ordinal);

	public void Add(string component, string hash, TextureTraits newer)
	{
		if (!_components.TryGetValue(component, out var textures))
			_components[component] = textures = new SortedDictionary<string, TextureTraits>(StringComparer.Ordinal);

		var older = textures.GetValueOrDefault(hash);
		textures[hash] = new TextureTraits { Dhash = newer.Dhash ?? older?.Dhash, Format = newer.Format ?? older?.Format };
	}

	public Dictionary<string, Dictionary<string, TextureTraits>> ToModel() =>
		_components.ToDictionary(component => component.Key, component => new Dictionary<string, TextureTraits>(component.Value));
}
