namespace ZZMI_Hub.Gui.Themes.Format;

public sealed class AtlasRegion
{
	public int X { get; set; }

	public int Y { get; set; }

	public int Width { get; set; }

	public int Height { get; set; }
}

public sealed class ThemeAtlas
{
	public string Image { get; set; } = "";

	public Dictionary<string, AtlasRegion> Regions { get; set; } = [];
}

public sealed record ThemeTexture(string Image, AtlasRegion? Region);
