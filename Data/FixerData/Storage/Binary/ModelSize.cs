using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary;

internal static class ModelSize
{
	public static long LayoutWeight(long elements) => 1 + elements;

	public static long RemapWeight(int targets) => 1 + targets;

	public static long Of(FixerDatabase database) => database.Characters.Sum(Of);

	private static long Of(CharacterHistory character) =>
		character.Versions.Sum(version => Of(version.Components)) + character.Lods.Sum(lod => Of(lod.Components))
		+ character.Textures.Values.Sum(textures => textures.Count);

	private static long Of(List<ComponentSnapshot> components) => components.Sum(Of);

	private static long Of(ComponentSnapshot component) =>
		component.Parts.Sum(part => 1L + part.Textures.Count)
		+ (component.Layouts is { } layouts ? LayoutWeight(layouts.Position.Count + layouts.Blend.Count + layouts.Texcoord.Count) : 0)
		+ (component.BoneRemap?.Values.Sum(targets => RemapWeight(targets.Count)) ?? 0);
}
