namespace ZZMI_Hub.Gui.Themes.Format;

public sealed class ThemeOption
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Description { get; set; } = "";

	public bool Default { get; set; }

	public Dictionary<string, string> Modules { get; set; } = [];
}
