namespace ZZMI_Hub.Gui.Themes;

public static class FontRoles
{
	public const string Display = "display";
	public const string Title = "title";
	public const string Heading = "heading";
	public const string Body = "body";
	public const string Label = "label";
	public const string Button = "button";
	public const string Mono = "mono";

	public static readonly IReadOnlyList<(string Role, string Description)> All =
	[
		(Display, "The wordmark"),
		(Title, "Page and section titles"),
		(Heading, "Headings in panels"),
		(Body, "Everything you read"),
		(Label, "Small labels above fields"),
		(Button, "Buttons, tabs and tools"),
		(Mono, "Hashes, paths and counters"),
	];
}
