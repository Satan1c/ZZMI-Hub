using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed record GameTexture(string Hash, string Slot, TextureTraits? Traits);

internal sealed record GamePart(string Name, int First, int Count, IReadOnlyDictionary<int, GameTexture> Textures, IReadOnlyDictionary<int, string> Glow);

internal sealed record GameComponent(string Name, ComponentSnapshot Hashes, IReadOnlyList<GamePart> Parts)
{
	public static List<GameComponent> InVersion(int? version) =>
	[
		.. SampleGame.Database.Characters.SelectMany(character =>
			(character.Versions.Find(v => v.Index == version) ?? character.Versions[^1]).Components.Select(c => Of(character, c, ""))
				.Concat(character.Lods.SelectMany(lod => lod.Components.Select(c => Of(character, c, $" LoD{lod.Level}"))))),
	];

	private static GameComponent Of(CharacterHistory character, ComponentSnapshot component, string level)
	{
		var name = $"{character.Name} {component.Name}";
		var traits = character.Textures.GetValueOrDefault(component.Name) ?? [];

		return new GameComponent(name + level, component, [.. component.Parts.Select(part => new GamePart(
			name + part.Class + level, part.FirstIndex, part.IndexCount!.Value, Textures(component, part, traits), GlowOf(name, part.Class)))]);
	}

	private static Dictionary<int, GameTexture> Textures(ComponentSnapshot component, PartSnapshot part, Dictionary<string, TextureTraits> traits)
	{
		var textures = part.Textures.Count > 0 ? part.Textures : component.Parts[0].Textures;

		return textures.ToDictionary(t => MainTextures.RegisterOf(t.Slot), t => new GameTexture(t.Hash, t.Slot, traits.GetValueOrDefault(t.Hash)));
	}

	private static Dictionary<int, string> GlowOf(string component, string part)
	{
		var own = SampleGame.Glow.Where(g => g.Target == component + part).ToList();

		return (own.Count > 0 ? own : SampleGame.Glow.Where(g => g.Target == component)).ToDictionary(g => g.Register, g => g.Slot);
	}
}
