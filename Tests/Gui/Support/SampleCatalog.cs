using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class SampleCatalog
{
	public static readonly ApiOption Mode = Option("mode", ToolOptionKind.Choice) with { Default = "x", Choices = ["x", "y"] };

	private static readonly ApiTool Fix = new("fix", "Repair", true,
	[
		Mode,
		Option("loud", ToolOptionKind.Flag),
		Option("prune", ToolOptionKind.Choice) with { Default = "on", Choices = ["on", "off"] },
	]);

	private static readonly ApiTool Report = new("report", "Report", false, [Option("name", ToolOptionKind.Text), Mode]);

	private static readonly ApiTool Bones = new("bones", "Remap by hand", true,
	[
		Option("manual", ToolOptionKind.Flag),
		Option("buffer", ToolOptionKind.Resource) with { Requires = "manual" },
		Option("pairs", ToolOptionKind.Mapping) with { Requires = "buffer" },
		Mode with { Requires = "!manual" },
	]);

	public static ToolSelectionViewModel Selection(params ApiPreset[] presets) => new(new ApiCatalog([Fix, Report, Bones], presets, []));

	public static ApiPreset Preset(string[] tools, params (string Option, string Value)[] defaults) =>
		new("preset", "", tools, tools, defaults.ToDictionary(d => d.Option, d => d.Value), IsUser: false);

	public static ApiOption Option(string name, ToolOptionKind kind) => new(name, "", kind, null, null);

	public static void Tick(this ToolSelectionViewModel selection, params string[] tools)
	{
		foreach (var tool in selection.Tools)
			tool.IsSelected = tools.Contains(tool.Id);
	}

	public static T Of<T>(this ToolSelectionViewModel selection, string key) where T : OptionViewModel =>
		(T)selection.Options.Single(o => o.Key == key);
}
