using Avalonia.Controls;

namespace ZZMI_Hub.Gui.Desktop.Theming;

internal static class ControlResources
{
	public static void Add(ResourceDictionary resources)
	{
		Both(resources, "Ground", "ThemeBackground", "ThemeControlLow");
		Both(resources, "Raised", "ThemeControlMid", "ThemeControlMidHigh", "ThemeControlHigh", "ThemeControlVeryHigh",
			"ThemeControlHighlightLow", "ThemeControlHighlightMid", "ThemeControlHighlightHigh");
		Both(resources, "Ink", "ThemeBorderLow", "ThemeBorderMid", "ThemeBorderHigh");
		Both(resources, "Text", "ThemeForeground");
		Both(resources, "TextFaint", "ThemeForegroundLow");
		Both(resources, "Select", "ThemeAccent", "ThemeAccent2", "ThemeAccent3", "ThemeAccent4");
		Both(resources, "Act", "Highlight", "Highlight2");
		Both(resources, "Alert", "Error");
		Both(resources, "Surface", "ErrorLow");
	}

	private static void Both(ResourceDictionary resources, string token, params string[] names)
	{
		foreach (var name in names)
		{
			resources[$"{name}Color"] = resources[$"Hub.{token}Color"];
			resources[$"{name}Brush"] = resources[$"Hub.{token}"];
		}
	}
}
