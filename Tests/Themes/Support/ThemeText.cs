using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Tokens;

namespace ZZMI_Hub.Tests.Themes.Support;

internal static class ThemeText
{
	public const string Overlay = "\"kind\": \"overlay\"";

	public static (string Name, string Text) Colors(string act) => ("colors.json", Act(act));

	public static string Act(string color) => $$"""{ "act": "{{color}}" }""";

	public static string Extends(string id) => $"\"extends\": \"{id}\"";

	public static (string Name, string Text) Manifest(string id, string members = "", params (string Name, string Text)[] files)
	{
		var modules = ThemeModules.All.Where(module => files.Any(file => file.Name == module + ".json")).Select(module => $"\"{module}\": \"{module}.json\"");
		string[] all = ["\"format\": 1", $"\"id\": \"{id}\"", $"\"name\": \"The {id}\"", $"\"modules\": {{ {string.Join(", ", modules)} }}", members];

		return (ThemeManifest.FileName, "{ " + string.Join(", ", all.Where(member => member != "")) + " }");
	}

	public static string Option(string id, string color, bool byDefault = false) =>
		$$"""{ "id": "{{id}}", "name": "{{id}}", "default": {{(byDefault ? "true" : "false")}}, "modules": { "colors": "{{color}}.json" } }""";

	public static string Options(params string[] options) => $"\"options\": [{string.Join(", ", options)}]";
}
