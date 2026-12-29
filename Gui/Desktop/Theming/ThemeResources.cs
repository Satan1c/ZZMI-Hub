using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Tokens;

namespace ZZMI_Hub.Gui.Desktop.Theming;

internal static class ThemeResources
{
	public static ResourceDictionary Build(Theme theme, IReadOnlyDictionary<string, FontFamily> fonts)
	{
		var resources = new ResourceDictionary();
		AddColors(resources, theme);
		AddFonts(resources, theme, fonts);
		AddShape(resources, theme);
		AddTextures(resources, theme);
		AddMotion(resources, theme);
		AddMetrics(resources, theme);
		ControlResources.Add(resources);
		return resources;
	}

	public static bool IsDark(this Theme theme)
	{
		var ground = Color(theme, "ground");
		return 0.2126 * ground.R + 0.7152 * ground.G + 0.0722 * ground.B < 128;
	}

	public static Color Color(string text, string fallback) =>
		Avalonia.Media.Color.TryParse(text, out var color) ? color : Avalonia.Media.Color.Parse(fallback);

	private static Color Color(Theme theme, string name) => Avalonia.Media.Color.Parse(theme.Text($"colors.{name}"));

	private static string Pascal(string name) => char.ToUpperInvariant(name[0]) + name[1..];

	private static void AddColors(ResourceDictionary resources, Theme theme)
	{
		foreach (var token in ThemeTokens.In(ThemeModules.Colors))
		{
			var color = Color(theme, token.Name);
			resources[$"Hub.{Pascal(token.Name)}Color"] = color;
			resources[$"Hub.{Pascal(token.Name)}"] = new SolidColorBrush(color);
		}
	}

	private static void AddFonts(ResourceDictionary resources, Theme theme, IReadOnlyDictionary<string, FontFamily> families)
	{
		foreach (var element in FontElements.All)
		{
			var font = theme.For(element);
			var name = Pascal(element.Id);
			resources[$"Hub.Font.{name}"] = families[element.Id];
			resources[$"Hub.Weight.{name}"] = (FontWeight)font.Weight;
			resources[$"Hub.Style.{name}"] = font.Italic ? FontStyle.Italic : FontStyle.Normal;
			resources[$"Hub.Upper.{name}"] = font.Upper;
			resources[$"Hub.Size.{name}"] = font.Size;
		}

		resources["Hub.Padding.Badge"] = Shifted(7, 1, theme.For(Element("badge")).Shift);
		resources["Hub.Padding.Tag"] = Shifted(10, 0, theme.For(Element("sectionNumber")).Shift);
	}

	private static FontElement Element(string id) => FontElements.All.Single(e => e.Id == id);

	private static Thickness Shifted(double sides, double rest, double shift) =>
		new(sides, Math.Max(0, rest + shift), sides, Math.Max(0, rest - shift));

	private static void AddShape(ResourceDictionary resources, Theme theme)
	{
		var outline = theme.Number("shape.outline");
		var radius = theme.Number("shape.radius");
		var drop = theme.Number("shape.shadow");
		var ink = Color(theme, "ink");

		resources["Hub.OutlineWidth"] = outline;
		resources["Hub.Outline"] = new Thickness(outline);
		resources["Hub.OutlineTop"] = new Thickness(0, outline, 0, 0);
		resources["Hub.OutlineBottom"] = new Thickness(0, 0, 0, outline);

		resources["Hub.RadiusSize"] = radius;
		resources["Hub.ShadowDepth"] = drop;
		resources["Hub.Radius"] = new CornerRadius(radius);
		resources["Hub.RadiusTop"] = new CornerRadius(radius, radius, 0, 0);
		resources["Hub.RadiusBottom"] = new CornerRadius(0, 0, radius, radius);
		resources["Hub.OutlineSides"] = new Thickness(outline, 0, outline, outline);
		resources["Hub.OutlineLeftRight"] = new Thickness(outline, 0);
		resources["Hub.SmallRadius"] = new CornerRadius(radius * 0.7);
		resources["Hub.ControlRadius"] = new CornerRadius(theme.Switch("shape.pills") ? 999 : radius * 0.7);

		resources["Hub.Notch"] = theme.Number("shape.notch");
		resources["Hub.Slant"] = theme.Number("shape.slant");

		resources["Hub.Shadow"] = Drop(drop, ink);
		resources["Hub.ShadowLift"] = Drop(drop == 0 ? 0 : drop + theme.Number("motion.lift"), ink);
		resources["Hub.ShadowPressed"] = Drop(Math.Max(0, drop - theme.Number("motion.press")), ink);
	}

	private static BoxShadows Drop(double offset, Color ink) =>
		offset == 0 ? default : new BoxShadows(new BoxShadow { OffsetY = offset, Color = ink });

	private static void AddTextures(ResourceDictionary resources, Theme theme)
	{
		var textures = new Textures();
		(IBrush Brush, Size Tile) Texture(string name, string color) => textures.Create(theme.Texture($"textures.{name}"), Color(theme, color));

		resources["Hub.GroundBrush"] = Texture("ground", "ground").Brush;
		resources["Hub.PanelBrush"] = Texture("panel", "surface").Brush;

		var (edge, edgeTile) = textures.Create(theme.Texture("textures.presets"), Colors.Transparent);
		resources["Hub.PresetEdgeBrush"] = edge;
		resources["Hub.PresetEdgeHeight"] = edgeTile.Height;

		var (busy, tile) = Texture("busy", "select");
		resources["Hub.BusyBrush"] = busy;
		resources["Hub.BusyTile"] = tile.Width;
		resources["Hub.BusyTextured"] = tile.Width > 0;
		resources["Hub.BusyPlain"] = tile.Width == 0;
		resources["Hub.BusyPeriod"] = theme.Number("motion.busyCrawl");
	}

	private static void AddMotion(ResourceDictionary resources, Theme theme)
	{
		resources["Hub.Motion.Lift"] = Translate(-theme.Number("motion.lift"));
		resources["Hub.Motion.Press"] = Translate(theme.Number("motion.press"));
		resources["Hub.Motion.TooltipDelay"] = (int)theme.Number("motion.tooltipDelay");
		resources["Hub.Motion.WordmarkTilt"] = Rotate(theme.Number("motion.wordmarkTilt"));
		resources["Hub.Motion.StickerTilt"] = Rotate(theme.Number("motion.stickerTilt"));
	}

	private static TransformOperations Translate(double y)
	{
		var builder = new TransformOperations.Builder(1);
		builder.AppendTranslate(0, y);
		return builder.Build();
	}

	private static TransformOperations Rotate(double degrees)
	{
		var builder = new TransformOperations.Builder(1);
		builder.AppendRotate(degrees * Math.PI / 180);
		return builder.Build();
	}

	private static void AddMetrics(ResourceDictionary resources, Theme theme)
	{
		var gap = theme.Number("metrics.gap");
		resources["Hub.Metrics.Gap"] = new Thickness(gap);
		resources["Hub.Metrics.GapSize"] = gap;
		resources["Hub.Metrics.PanelPadding"] = new Thickness(theme.Number("metrics.panelPadding"));
		resources["Hub.Metrics.ControlHeight"] = theme.Number("metrics.controlHeight");
		resources["Hub.Metrics.BigControlHeight"] = theme.Number("metrics.bigControlHeight");
		resources["Hub.Metrics.SmallControlHeight"] = theme.Number("metrics.smallControlHeight");
		resources["Hub.Metrics.ToolHeight"] = theme.Number("metrics.toolHeight");
		resources["Hub.Metrics.ToolColumns"] = (int)theme.Number("metrics.toolColumns");
	}
}
