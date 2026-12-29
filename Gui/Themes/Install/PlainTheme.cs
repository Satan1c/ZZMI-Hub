using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Tokens;

namespace ZZMI_Hub.Gui.Themes.Install;

public static class PlainTheme
{
	private static readonly FrozenDictionary<string, string> ModuleNotes = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		[ThemeModules.Colors] = "Colours of surfaces, text and accents",
		[ThemeModules.Fonts] = "Fonts: seven roles, then every place text appears, each following its role unless it says otherwise",
		[ThemeModules.Shape] = "Outlines, corners, the panel notch, tag slant and the hard shadow under buttons",
		[ThemeModules.Textures] = "Images tiled over a colour; the manifest's atlases hold them",
		[ThemeModules.Motion] = "How buttons lift and sink, how the busy bar crawls, tooltip delay and tilts",
		[ThemeModules.Metrics] = "Spacing, control heights and the tool grid",
	}.ToFrozenDictionary(StringComparer.Ordinal);

	public static IReadOnlyDictionary<string, string> Files(string version)
	{
		var files = new Dictionary<string, string>(StringComparer.Ordinal) { [ThemeManifest.FileName] = Manifest(version) };
		foreach (var module in ThemeModules.All)
			files[$"{module}.json"] = Module(module);

		return files;
	}

	public static bool Refresh(string themesFolder, string version)
	{
		var folder = Path.Combine(themesFolder, ThemeManifest.PlainId);
		var manifest = Path.Combine(folder, ThemeManifest.FileName);
		if (File.Exists(manifest) && InstalledThemes.Load(folder).Manifest?.Version == version)
			return false;

		Directory.CreateDirectory(folder);
		foreach (var (name, text) in Files(version))
			File.WriteAllText(Path.Combine(folder, name), text);

		return true;
	}

	private static string Manifest(string version)
	{
		var modules = string.Join(",\n", ThemeModules.All.Select(m => $"\t\t{Json(m)}: {Json($"{m}.json")}"));
		return $$"""
			// The built-in look, written out in full. Copy this folder under a new id to start a theme, then change
			// what you like and delete what you do not change. ZZMI-Hub rewrites this one when it updates.
			{
				// The theme format; ZZMI-Hub lists themes in other formats but cannot use them.
				"format": {{ThemeManifest.CurrentFormat}},

				// Lower-case letters, digits, '-' and '_', matching the folder's name; "plain" is kept for this one.
				"id": "plain",
				"name": "Plain",
				"version": {{Json(version)}},
				"author": "ZZMI-Hub",
				"description": "The built-in look: every value a theme can set, at its default.",

				// "theme" is chosen as the look; an "overlay" is stacked over it and brings only its own values,
				// so "extends" is ignored.
				"kind": "theme",

				// A theme to start from, so this one only writes what it changes; null for this built-in look.
				"extends": null,

				// Font files the theme brings, such as "fonts/Rubik-Bold.ttf"; roles and elements name their families.
				"fonts": [],

				// Texture atlases by name, such as "mine": "textures/mine.atlas.json", each naming its image and regions:
				// { "image": "mine.png", "regions": { "stripes": { "x": 0, "y": 0, "width": 22, "height": 22 } } }
				// Textures then pick a region as "mine:stripes".
				"atlases": {},

				// Module files; a theme lists only the ones it has.
				"modules": {
			{{modules}}
				},

				// Switches a person can turn on; each one's modules apply right after this theme's own, in this order:
				// { "id": "high-contrast", "name": "High contrast", "description": "Stronger text", "default": false,
				//   "modules": { "colors": "high-contrast.colors.json" } }
				"options": []
			}

			""";
	}

	private static string Module(string module)
	{
		var text = new StringBuilder();
		text.Append(CultureInfo.InvariantCulture, $"// {ModuleNotes[module]}.\n{{\n");

		string? group = null;
		var tokens = ThemeTokens.In(module).ToList();
		foreach (var token in tokens)
		{
			if (token.Group != group)
			{
				text.Append(CultureInfo.InvariantCulture, $"{(group is null ? "" : "\n")}\t// {token.Group}\n");
				group = token.Group;
			}

			var comma = token == tokens[^1] ? "" : ",";
			text.Append(CultureInfo.InvariantCulture, $"\t// {token.Description}. Takes {Accepts(token)}.\n\t{Json(token.Name)}: {Value(token)}{comma}\n");
		}

		return text.Append("}\n").ToString();
	}

	private static string Accepts(ThemeToken token) => token.Kind switch
	{
		TokenKind.Color => "#RRGGBB or #AARRGGBB",
		TokenKind.Number => $"{Number(token.Min)} to {Number(token.Max)}{(token.Optional ? ", or null" : "")}",
		TokenKind.Switch => token.Optional ? "true, false or null" : "true or false",
		TokenKind.Choice => $"one of {string.Join(", ", token.Choices)}",
		TokenKind.Font => "a family name, or several separated by commas" + (token.Optional ? "; null or empty for the default" : ""),
		_ => "none, an image file in the theme, or atlas:region",
	};

	private static string Value(ThemeToken token) => token switch
	{
		{ Default: "" } => "null",
		{ Kind: TokenKind.Number or TokenKind.Switch } => token.Default,
		_ => Json(token.Default),
	};

	private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

	private static string Json(string text) => JsonSerializer.Serialize(text, ThemeJson.Default.String);
}
