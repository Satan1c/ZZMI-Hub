using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.Themes.Layers;

internal static class ThemeAtlases
{
	public const string None = "none";

	public sealed record Atlas(string Image, Dictionary<string, AtlasRegion> Regions);

	public static ThemeTexture? Find(IReadOnlyDictionary<string, Atlas> atlases, string value) =>
		value.Split(':') is [var name, var region] && atlases.TryGetValue(name, out var atlas) && atlas.Regions.TryGetValue(region, out var rect)
			? new ThemeTexture(atlas.Image, rect)
			: null;

	public static Dictionary<string, Atlas> Read(ThemeManifest manifest, string? folder, List<Message> problems)
	{
		var atlases = new Dictionary<string, Atlas>(StringComparer.Ordinal);
		foreach (var (name, file) in manifest.Atlases)
		{
			if (ThemeFiles.Find(folder, file) is not { } path)
				problems.Add(Message.Of(MessageCode.PathMissing, file));
			else if (Load(path, problems) is { } atlas && Image(atlas, path, folder, file, problems) is { } image)
				atlases[name] = new Atlas(image, Regions(atlas, name, problems));
		}

		return atlases;
	}

	private static ThemeAtlas? Load(string path, List<Message> problems)
	{
		try
		{
			return JsonSerializer.Deserialize(File.ReadAllText(path), ThemeJson.Default.ThemeAtlas) ?? new ThemeAtlas();
		}
		catch (Exception exception) when (ThemeProblems.IsReadFailure(exception))
		{
			problems.Add(ThemeProblems.Unread(Path.GetFileName(path), exception));
			return null;
		}
	}

	private static string? Image(ThemeAtlas atlas, string path, string? folder, string file, List<Message> problems)
	{
		var relative = Path.Combine(Path.GetDirectoryName(file) ?? "", atlas.Image);
		if (ThemeFiles.Find(folder, relative) is { } image && atlas.Image.Length > 0)
			return image;

		problems.Add(Message.Of(MessageCode.PathMissing, relative));
		return null;
	}

	private static Dictionary<string, AtlasRegion> Regions(ThemeAtlas atlas, string name, List<Message> problems)
	{
		var regions = new Dictionary<string, AtlasRegion>(StringComparer.Ordinal);
		foreach (var (region, rect) in atlas.Regions)
		{
			if (rect is { X: >= 0, Y: >= 0, Width: > 0, Height: > 0 })
				regions[region] = rect;
			else
				problems.Add(Message.Of(MessageCode.ThemeRegionNoSize, $"{name}:{region}"));
		}

		return regions;
	}
}
