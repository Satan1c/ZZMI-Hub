using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Dumps;
using ZZMI_Hub.Data.FixerData.Lods;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.LodOverrides;

public static class LodDumps
{
	public static FixerDatabase Load(string folder)
	{
		if (!Directory.Exists(folder))
			throw new MessageException(MessageCode.PathMissing, folder);

		var groups = LodFolderNames.Group(Folders(folder));
		return new FixerDatabase { Source = "dumps:" + folder, Characters = [.. groups.Select(g => Character(folder, g)).OfType<CharacterHistory>()] };
	}

	private static IEnumerable<string> Folders(string root) =>
		Directory.GetDirectories(root)
			.Select(Path.GetFileName).OfType<string>()
			.SelectMany(top => Subfolders(root, top).Select(name => $"{top}/{name}").Prepend(top));

	private static IEnumerable<string> Subfolders(string root, string top)
	{
		try
		{
			return Directory.GetDirectories(Path.Combine(root, top)).Select(Path.GetFileName).OfType<string>().ToList();
		}
		catch (Exception e) when (e is UnauthorizedAccessException or IOException)
		{
			return [];
		}
	}

	private static CharacterHistory? Character(string root, LodFolderGroup group)
	{
		if (Read(root, group.Base) is not { } lod0)
			return null;

		return new CharacterHistory
		{
			Name = group.Character,
			Versions = [new CharacterVersion { Components = lod0 }],
			Lods = [.. group.Levels.Select(l => Read(root, l.Folder) is { } components ? new LodLevel { Level = l.Level, Components = Relabel(lod0, components) } : null).OfType<LodLevel>()],
		};
	}

	private static List<ComponentSnapshot> Relabel(List<ComponentSnapshot> lod0, List<ComponentSnapshot> components)
	{
		foreach (var component in components)
		{
			if (lod0.FirstOrDefault(c => c.Name.Equals(component.Name, StringComparison.OrdinalIgnoreCase)) is { } counterpart)
				LodPartMatch.Of(counterpart.Parts, component.Parts, null, null).Relabel(component);
		}

		return components;
	}

	private static List<ComponentSnapshot>? Read(string root, string folder) =>
		OptionalFile.ReadAllTextOrNull(Path.Combine(root, folder, "hash.json")) is { } json ? HashJson.Read(json) : null;
}
