using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Components;

internal static class ComponentLookup
{
	public static Dictionary<string, ComponentSnapshot> ByName(List<ComponentSnapshot> components)
	{
		var byName = new Dictionary<string, ComponentSnapshot>(StringComparer.Ordinal);
		foreach (var component in components)
			byName[component.Name] = component;

		return byName;
	}

	public static Dictionary<string, ComponentSnapshot> OfLast(List<CharacterVersion> versions) =>
		versions.Count > 0 ? ByName(versions[^1].Components) : [];
}
