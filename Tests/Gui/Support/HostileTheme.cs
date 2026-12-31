using System.Text.Json;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Tokens;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class HostileTheme
{
	private const string Font = "Rubik-Medium.ttf";
	private const string FontFamily = "Rubik";
	private const string Transparent = "#00000000";

	public static void AddAll(ThemeFolder folder)
	{
		Add(folder, "transparent", colors: Colors(Transparent));
		Add(folder, "same-as-text", colors: Colors("#FFFFFF"));
		Add(folder, "huge-text", fonts: Sizes());
		Add(folder, "all-at-once", Colors(Transparent), Sizes().Concat(Families()).ToDictionary());
	}

	private static Dictionary<string, object> Colors(string color) => ThemeTokens.In(ThemeModules.Colors).ToDictionary(token => token.Name, object (_) => color);

	private static Dictionary<string, object> Sizes() => FontElements.All.ToDictionary(element => $"element.{element.Id}.size", object (_) => 96);

	private static Dictionary<string, object> Families() => FontRoles.All.ToDictionary(role => $"role.{role.Role}.family", object (_) => FontFamily);

	private static void Add(ThemeFolder folder, string id, Dictionary<string, object>? colors = null, Dictionary<string, object>? fonts = null)
	{
		var font = folder.PathOf(id, "fonts", Font);
		Directory.CreateDirectory(Path.GetDirectoryName(font)!);
		File.Copy(Path.Combine(ThemeFolder.Shipped, "street", "fonts", Font), font, overwrite: true);

		folder.Add(id, $"\"fonts\": [\"fonts/{Font}\"]", ("colors.json", JsonSerializer.Serialize(colors ?? [])), ("fonts.json", JsonSerializer.Serialize(fonts ?? [])));
	}
}
