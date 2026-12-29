using System.Text.Json;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Tokens;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class HostileTheme
{
	private const string Font = "Rubik-Medium.ttf";
	private const string FontFamily = "Rubik";

	public static string Invisible(string id, string color = "#00000000") =>
		Add(id, colors: ThemeTokens.In(ThemeModules.Colors).ToDictionary(token => token.Name, object (_) => color));

	public static string Huge(string id) => Add(id, fonts: Sizes());

	public static string Everything(string id)
	{
		var colors = ThemeTokens.In(ThemeModules.Colors).ToDictionary(token => token.Name, object (_) => "#00000000");
		var fonts = Sizes().Concat(Families()).ToDictionary();

		return Add(id, colors, fonts);
	}

	private static Dictionary<string, object> Sizes() => FontElements.All.ToDictionary(element => $"element.{element.Id}.size", object (_) => 96);

	private static Dictionary<string, object> Families() => FontRoles.All.ToDictionary(role => $"role.{role.Role}.family", object (_) => FontFamily);

	private static string Add(string id, Dictionary<string, object>? colors = null, Dictionary<string, object>? fonts = null)
	{
		var folder = AppThemes.Folder;
		var font = folder.PathOf(id, "fonts", Font);
		Directory.CreateDirectory(Path.GetDirectoryName(font)!);
		File.Copy(Path.Combine(ThemeFolder.Shipped, "street", "fonts", Font), font, overwrite: true);

		folder.Add(id, $"\"fonts\": [\"fonts/{Font}\"]", ("colors.json", JsonSerializer.Serialize(colors ?? [])), ("fonts.json", JsonSerializer.Serialize(fonts ?? [])));

		return id;
	}
}
