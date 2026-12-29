namespace ZZMI_Hub.Gui.Themes;

public sealed record FontElement(string Id, string Role, double Size, string Description);

public static class FontElements
{
	public static readonly IReadOnlyList<FontElement> All =
	[
		new("wordmark", FontRoles.Display, 26, "The ZZMI·HUB wordmark"),
		new("pageTitle", FontRoles.Title, 44, "Page titles: Run report, Analysis, Settings"),
		new("sectionTitle", FontRoles.Title, 26, "Section titles: Presets, Tools, Themes"),
		new("sectionNumber", FontRoles.Title, 16, "The numbers on section tags"),
		new("heading", FontRoles.Heading, 16, "Headings inside panels and cards"),
		new("body", FontRoles.Body, 14, "Everything else you read"),
		new("hint", FontRoles.Body, 13, "Small hints under controls"),
		new("label", FontRoles.Label, 12, "Labels next to fields and chips"),
		new("button", FontRoles.Button, 14, "Buttons"),
		new("tool", FontRoles.Button, 14, "Tool pills"),
		new("tab", FontRoles.Button, 14, "Page and view pills"),
		new("badge", FontRoles.Label, 11, "Badges: levels and counts"),
		new("sticker", FontRoles.Button, 15, "Stuck-on notes, such as an empty page's"),
		new("tooltip", FontRoles.Body, 13, "Tooltips"),
		new("field", FontRoles.Body, 14, "Text boxes and dropdowns"),
		new("path", FontRoles.Mono, 14, "The path box"),
		new("code", FontRoles.Mono, 13, "File names, steps, versions and counters"),
		new("status", FontRoles.Body, 14, "The status line"),
	];
}
