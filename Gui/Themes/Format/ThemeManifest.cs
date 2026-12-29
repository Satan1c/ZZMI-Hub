namespace ZZMI_Hub.Gui.Themes.Format;

public sealed class ThemeManifest
{
	public const string FileName = "manifest.json";
	public const int CurrentFormat = 1;
	public const string PlainId = "plain";

	public const string ThemeKind = "theme";
	public const string OverlayKind = "overlay";

	public int Format { get; set; }

	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Version { get; set; } = "1.0.0";

	public string Author { get; set; } = "";

	public string Description { get; set; } = "";

	public string? Git { get; set; }

	public string Kind { get; set; } = ThemeKind;

	public bool IsOverlay => Kind == OverlayKind;

	public string? Extends { get; set; }

	public List<string> Fonts { get; set; } = [];

	public Dictionary<string, string> Atlases { get; set; } = [];

	public Dictionary<string, string> Modules { get; set; } = [];

	public List<ThemeOption> Options { get; set; } = [];
}
