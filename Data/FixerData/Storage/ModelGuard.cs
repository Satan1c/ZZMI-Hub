using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Storage;

internal static class ModelGuard
{
	public static void Check(FixerDatabase database)
	{
		Present(database.Source, "source");
		foreach (var character in Present(database.Characters, "characters"))
			Check(character);

		foreach (var hash in Present(database.SharedHashes, "shared hashes"))
			Present(hash, "shared hash");
	}

	private static void Check(CharacterHistory character)
	{
		Present(character, "character");
		Present(character.Name, "character name");

		foreach (var version in Present(character.Versions, "versions"))
			Components(Present(version, "version").Components);

		foreach (var lod in Present(character.Lods, "LoD levels"))
			Components(Present(lod, "LoD level").Components);

		foreach (var transition in Present(character.Transitions, "transitions"))
			Check(Present(transition, "transition"));

		foreach (var textures in Present(character.Textures, "texture table").Values)
			foreach (var traits in Present(textures, "component textures").Values)
				Present(traits, "texture traits");
	}

	private static void Components(List<ComponentSnapshot> components)
	{
		foreach (var component in Present(components, "components"))
			Check(Present(component, "component"));
	}

	private static void Check(ComponentSnapshot component)
	{
		Present(component.Name, "component name");

		foreach (var part in Present(component.Parts, "parts"))
		{
			Present(part, "part");
			Present(part.Class, "part class");

			foreach (var texture in Present(part.Textures, "textures"))
			{
				Present(texture, "texture");
				Present(texture.Slot, "texture slot");
				Present(texture.Extension, "texture extension");
			}
		}

		if (component.Layouts is { } layouts)
			foreach (var list in new[] { layouts.Position, layouts.Blend, layouts.Texcoord })
				foreach (var element in Present(list, "layout list"))
					Present(element, "layout element");
	}

	private static void Check(VersionTransition transition)
	{
		foreach (var step in Present(transition.Components, "transition steps"))
		{
			Present(step, "transition step");
			Present(step.From, "transition component");

			foreach (var target in Present(step.Targets, "transition targets"))
				Check(Present(target, "transition target"));
		}
	}

	private static void Check(ComponentTarget target)
	{
		Present(target.Component, "transition component");

		foreach (var link in Present(target.Bones, "bones").Values)
			Present(link, "bone");

		foreach (var flow in Present(target.Parts, "part flows"))
		{
			Present(flow, "part flow");
			Present(flow.From, "part flow class");
			Present(flow.To, "part flow class");
		}
	}

	private static T Present<T>(T? value, string what) where T : class => value ?? throw new MissingValueException(what);
}

internal sealed class MissingValueException(string what) : Exception($"The fixer data has no {what}.")
{
	public string What { get; } = what;
}
