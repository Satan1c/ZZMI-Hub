using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Glow;

public sealed class AssetComponents(IReadOnlyDictionary<string, IReadOnlyList<ComponentSnapshot>> characters)
{
	public static AssetComponents From(FixerDatabase database)
	{
		var characters = new Dictionary<string, IReadOnlyList<ComponentSnapshot>>(StringComparer.Ordinal);
		foreach (var character in database.Characters.Where(c => c.Versions.Count > 0))
			characters.TryAdd(character.Name, character.Latest().Components);

		return new AssetComponents(characters);
	}

	public GlowTarget? Resolve(string character, string token)
	{
		var components = characters.GetValueOrDefault(character) ?? [];
		var matches = components
			.SelectMany(component => Targets(character, component))
			.Where(target => Spelling(target) == token)
			.Distinct()
			.ToList();

		return matches.Count == 1 ? matches[0] : null;
	}

	private static IEnumerable<GlowTarget> Targets(string character, ComponentSnapshot component) =>
		component.Parts.Where(part => part.Classified).Select(part => new GlowTarget(character, component.Name, part.Class))
			.Prepend(new GlowTarget(character, component.Name, null));

	private static string Spelling(GlowTarget target) => target.Component + target.Part;
}
