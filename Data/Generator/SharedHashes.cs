using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator;

public static class SharedHashes
{
	public static List<string> Of(IEnumerable<CharacterHistory> characters)
	{
		var owners = new Dictionary<string, HashSet<string>>();

		foreach (var character in characters)
		{
			foreach (var hash in HashesOf(character))
			{
				if (!owners.TryGetValue(hash, out var names))
					owners[hash] = names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

				names.Add(character.Name);
			}
		}

		return [.. owners.Where(o => o.Value.Count >= 2).Select(o => o.Key).Order(StringComparer.Ordinal)];
	}

	private static IEnumerable<string> HashesOf(CharacterHistory character) =>
		character.Versions.SelectMany(v => v.Components).Concat(character.Lods.SelectMany(l => l.Components)).SelectMany(HashesOf).Distinct();

	private static IEnumerable<string> HashesOf(ComponentSnapshot component) =>
		new[] { component.Ib, component.Position, component.Blend, component.Texcoord, component.Draw }
			.Concat(component.Parts.SelectMany(p => p.Textures).Select(t => t.Hash))
			.Where(hash => !string.IsNullOrWhiteSpace(hash))
			.Select(hash => hash!.Trim().ToLowerInvariant());
}
