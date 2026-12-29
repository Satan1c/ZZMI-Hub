using System.Collections.Frozen;
using System.Globalization;

namespace ZZMI_Hub.Gui.Themes.Tokens;

public static class ThemeTokens
{
	public static readonly IReadOnlyList<ThemeToken> All = [.. Colors(), .. Fonts(), .. Shape(), .. Textures(), .. Motion(), .. Metrics()];

	private static readonly FrozenDictionary<string, ThemeToken> ByKey = All.ToFrozenDictionary(t => t.Key, StringComparer.Ordinal);

	public static ThemeToken? Find(string key) => ByKey.GetValueOrDefault(key);

	public static IEnumerable<ThemeToken> In(string module) => All.Where(t => t.Module == module);

	private static IEnumerable<ThemeToken> Colors()
	{
		(string Name, string Default, string Description)[] colors =
		[
			("ground", "#1E1F22", "Behind everything"),
			("surface", "#2B2D31", "Panels and bars"),
			("raised", "#383A40", "Cards, inputs and list rows"),
			("ink", "#111214", "Outlines and hard shadows"),
			("paper", "#E3E5E8", "Light notes and tooltips"),
			("text", "#F2F3F5", "Text"),
			("textDim", "#B5BAC1", "Secondary text"),
			("textFaint", "#949BA4", "Hints and placeholders"),
			("act", "#7CB7FF", "Primary actions and changes"),
			("select", "#F0C674", "The chosen tab, tool or preset; warnings"),
			("alert", "#F28B82", "Errors and destructive actions"),
			("focus", "#8AB4F8", "Focus rings"),
			("pop", "#C58AF9", "Rare highlights"),
			("off", "#4E5058", "Disabled fills"),
			("onAccent", "#111214", "Text on accent and paper fills"),
			("codeSection", "#E5C07B", "Section headers in shown .ini code"),
			("codePrefix", "#D19A66", "Kind prefixes of section names in shown .ini code"),
			("codeKey", "#7CB7FF", "Keys in shown .ini code"),
			("codeValue", "#E3E5E8", "Plain values in shown .ini code"),
			("codeReference", "#C58AF9", "Resource names in shown .ini code"),
			("codeVariable", "#56B6C2", "Variables in shown .ini code"),
			("codeNumber", "#98C379", "Numbers and hashes in shown .ini code"),
			("codeComment", "#8B919C", "Comments in shown .ini code"),
		];

		return colors.Select(c => new ThemeToken(ThemeModules.Colors, c.Name, TokenKind.Color, c.Default, "Colours", c.Description));
	}

	private static IEnumerable<ThemeToken> Fonts()
	{
		foreach (var (role, description) in FontRoles.All)
		{
			var group = $"Fonts: {description}";
			yield return Font($"role.{role}.family", role == FontRoles.Mono ? "Cascadia Mono, Consolas, DejaVu Sans Mono, Menlo" : "", group, "Family; the app's own font when empty") with { Optional = role != FontRoles.Mono };
			yield return Number(ThemeModules.Fonts, $"role.{role}.weight", role is FontRoles.Body or FontRoles.Mono ? 400 : 700, 100, 950, group, "Weight; 400 is regular, 700 bold");
			yield return Switch(ThemeModules.Fonts, $"role.{role}.italic", false, group, "Italic");
			yield return Switch(ThemeModules.Fonts, $"role.{role}.upper", false, group, "Capitals");
			yield return Number(
				ThemeModules.Fonts,
				$"role.{role}.shift",
				role is FontRoles.Display or FontRoles.Title ? 2 : 1,
				-4,
				4,
				group,
				"Shift of text in small boxes in px; positive moves it down");
		}

		foreach (var element in FontElements.All)
		{
			var group = $"Text: {element.Description}";
			yield return new ThemeToken(ThemeModules.Fonts, $"element.{element.Id}.role", TokenKind.Choice, element.Role, group, "The role it takes its font from")
			{
				Choices = [.. FontRoles.All.Select(r => r.Role)],
			};
			yield return Font($"element.{element.Id}.family", "", group, "Family; the role's when empty") with { Optional = true };
			yield return Number(ThemeModules.Fonts, $"element.{element.Id}.weight", 0, 100, 950, group, "Weight; the role's when empty") with { Default = "", Optional = true };
			yield return Switch(ThemeModules.Fonts, $"element.{element.Id}.italic", false, group, "Italic; the role's when empty") with { Default = "", Optional = true };
			yield return Switch(ThemeModules.Fonts, $"element.{element.Id}.upper", false, group, "Capitals; the role's when empty") with { Default = "", Optional = true };
			yield return Number(ThemeModules.Fonts, $"element.{element.Id}.size", element.Size, 6, 96, group, "Size in px");
		}
	}

	private static IEnumerable<ThemeToken> Shape() =>
	[
		Number(ThemeModules.Shape, "outline", 1, 0, 8, "Shape", "Outline width in px"),
		Number(ThemeModules.Shape, "radius", 8, 0, 40, "Shape", "Corner radius of panels and cards in px"),
		Switch(ThemeModules.Shape, "pills", false, "Shape", "Buttons, tabs and tools as fully rounded pills"),
		Number(ThemeModules.Shape, "notch", 0, 0, 48, "Shape", "The cut-off top-right corner of the tools panel in px"),
		Number(ThemeModules.Shape, "slant", 0, -30, 30, "Shape", "Skew of section tags in degrees"),
		Number(ThemeModules.Shape, "shadow", 0, 0, 12, "Shape", "Drop of the hard shadow under buttons in px; 0 for flat"),
	];

	private static IEnumerable<ThemeToken> Textures() =>
	[
		new(ThemeModules.Textures, "ground", TokenKind.Texture, "none", "Textures", "Tiled over the ground colour, behind everything"),
		new(ThemeModules.Textures, "panel", TokenKind.Texture, "none", "Textures", "Tiled over the surface colour of the report panel"),
		new(ThemeModules.Textures, "presets", TokenKind.Texture, "none", "Textures", "The edge above and below the presets, which then sit on a dark strip; a plain row of buttons when none"),
		new(ThemeModules.Textures, "busy", TokenKind.Texture, "none", "Textures", "Tiled over the select colour, crawling while the app works; a plain progress bar when none"),
	];

	private static IEnumerable<ThemeToken> Motion() =>
	[
		Number(ThemeModules.Motion, "lift", 3, 0, 12, "Motion", "How far buttons rise on hover, in px"),
		Number(ThemeModules.Motion, "press", 3, 0, 12, "Motion", "How far buttons sink when pressed, in px"),
		Number(ThemeModules.Motion, "busyCrawl", 600, 0, 10000, "Motion", "Time the busy texture takes to crawl one tile, in ms; 0 to keep it still"),
		Number(ThemeModules.Motion, "tooltipDelay", 1000, 0, 3000, "Motion", "Wait before a tooltip shows, in ms"),
		Number(ThemeModules.Motion, "wordmarkTilt", 0, -15, 15, "Motion", "Tilt of the wordmark in degrees"),
		Number(ThemeModules.Motion, "stickerTilt", 0, -15, 15, "Motion", "Tilt of stuck-on notes in degrees"),
	];

	private static IEnumerable<ThemeToken> Metrics() =>
	[
		Number(ThemeModules.Metrics, "gap", 20, 0, 64, "Spacing", "Space around and between the main panels, in px"),
		Number(ThemeModules.Metrics, "panelPadding", 18, 0, 64, "Spacing", "Space inside panels and cards, in px"),
		Number(ThemeModules.Metrics, "controlHeight", 40, 24, 80, "Sizes", "Height of buttons and fields, in px"),
		Number(ThemeModules.Metrics, "bigControlHeight", 52, 24, 96, "Sizes", "Height of the Run, Analyze and Restore buttons, in px"),
		Number(ThemeModules.Metrics, "smallControlHeight", 32, 20, 64, "Sizes", "Height of small buttons, in px"),
		Number(ThemeModules.Metrics, "toolHeight", 44, 24, 96, "Sizes", "Height of tool pills, in px"),
		Number(ThemeModules.Metrics, "toolColumns", 2, 1, 4, "Sizes", "Columns of tool pills"),
	];

	private static ThemeToken Number(string module, string name, double value, double min, double max, string group, string description) =>
		new(module, name, TokenKind.Number, value.ToString(CultureInfo.InvariantCulture), group, description) { Min = min, Max = max };

	private static ThemeToken Switch(string module, string name, bool value, string group, string description) =>
		new(module, name, TokenKind.Switch, value ? "true" : "false", group, description);

	private static ThemeToken Font(string name, string value, string group, string description) =>
		new(ThemeModules.Fonts, name, TokenKind.Font, value, group, description);
}
