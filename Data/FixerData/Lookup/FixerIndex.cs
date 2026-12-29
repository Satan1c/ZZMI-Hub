using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Lookup;

public sealed class FixerIndex
{
	private readonly Dictionary<string, List<HashRef>> _byHash = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _drawHashes = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _sharedHashes;
	private readonly HashSet<string> _sharedTextureHashes;

	public FixerIndex(FixerDatabase database)
	{
		Database = BorrowedTextures.Fill(database);
		_sharedHashes = new HashSet<string>(database.SharedHashes, StringComparer.OrdinalIgnoreCase);
		_sharedTextureHashes = SharedTextureHashes(database);

		foreach (var character in Database.Characters)
		{
			foreach (var version in character.Versions)
			{
				foreach (var component in version.Components)
					IndexComponent(character, version, component);
			}

			foreach (var lod in character.Lods)
			{
				foreach (var component in lod.Components)
					IndexComponent(character, character.Latest(), component, lod.Level);
			}
		}
	}

	public FixerDatabase Database { get; }

	public IReadOnlyList<HashRef> Find(string hash) =>
		_byHash.TryGetValue(hash.Trim(), out var refs) ? refs : [];

	public bool IsDrawHash(string? hash) => hash is not null && _drawHashes.Contains(hash.Trim());

	public bool IsShared(string? hash) => hash is not null && _sharedHashes.Contains(hash.Trim());

	public bool IsSharedTextureHash(string? hash) => hash is not null && _sharedTextureHashes.Contains(hash.Trim());

	public static TextureTraits? Texture(CharacterHistory character, ComponentSnapshot component, string? hash) =>
		hash is null ? null : character.Textures.GetValueOrDefault(component.Name)?.GetValueOrDefault(hash.Trim().ToLowerInvariant());

	public static ComponentSnapshot? Component(CharacterVersion version, string name) =>
		version.Components.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

	public static IEnumerable<VersionTransition> Transitions(CharacterHistory character, int from, int to) =>
		character.Transitions.Where(t => t.From >= from && t.To <= to).OrderBy(t => t.From);

	public static IEnumerable<(VersionTransition Transition, ComponentTransition Component)> Lineage(
		CharacterHistory character, int fromVersion, string component)
	{
		var name = component;
		foreach (var transition in Transitions(character, fromVersion, character.Latest().Index))
		{
			var step = transition.Components.FirstOrDefault(c => c.From.Equals(name, StringComparison.OrdinalIgnoreCase));
			if (step is null)
				continue;

			yield return (transition, step);
			if (step.IsSplit)
				yield break;

			name = step.Targets[0].Component;
		}
	}

	private static HashSet<string> SharedTextureHashes(FixerDatabase database) =>
		database.Characters
			.SelectMany(character => character.Textures.Values)
			.SelectMany(textures => textures)
			.Where(texture => texture.Value.Dhash is not null)
			.GroupBy(texture => texture.Key, texture => texture.Value.Dhash, StringComparer.OrdinalIgnoreCase)
			.Where(dhashes => dhashes.Distinct().Skip(1).Any())
			.Select(dhashes => dhashes.Key)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);

	private void IndexComponent(CharacterHistory character, CharacterVersion version, ComponentSnapshot component, int? lod = null)
	{
		var owner = $"{character.Name}/{component.Name}";

		Add(component.Ib, new HashRef(character, version, component, owner, HashKind.Ib, Lod: lod));
		Add(component.Position, new HashRef(character, version, component, owner, HashKind.Position, Lod: lod));
		Add(component.Blend, new HashRef(character, version, component, owner, HashKind.Blend, Lod: lod));
		Add(component.Texcoord, new HashRef(character, version, component, owner, HashKind.Texcoord, Lod: lod));
		Add(component.Draw, new HashRef(character, version, component, owner, HashKind.Draw, Lod: lod));
		AddDraw(component.Draw);

		if (lod is not null)
			return;

		foreach (var part in component.Parts)
		{
			foreach (var texture in part.Textures)
				Add(texture.Hash, new HashRef(character, version, component, owner, HashKind.Texture, part, texture));
		}
	}

	private void AddDraw(string? hash)
	{
		if (!string.IsNullOrWhiteSpace(hash))
			_drawHashes.Add(hash.Trim());
	}

	private void Add(string? hash, HashRef reference)
	{
		if (string.IsNullOrWhiteSpace(hash))
			return;

		if (!_byHash.TryGetValue(hash, out var refs))
			_byHash[hash] = refs = [];

		refs.Add(reference);
	}
}
