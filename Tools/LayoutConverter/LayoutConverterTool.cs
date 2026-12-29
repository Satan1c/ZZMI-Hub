using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;

namespace ZZMI_Hub.Tools.LayoutConverter;

public sealed class LayoutConverterTool : ITool
{
	public static readonly ToolOption Resource = new("resource", "The buffer to convert", ToolOptionKind.Resource);
	public static readonly ToolOption From = new("from", "The layout the buffer is in now", ToolOptionKind.Layout) { Requires = "resource", Fill = LayoutFill.Source };
	public static readonly ToolOption To = new("to", "The layout the game reads; add or remove elements here", ToolOptionKind.Layout) { Requires = "resource", Fill = LayoutFill.Target };

	public string Id => ToolIds.Layout;

	public string Summary => "Convert any one buffer between layouts by hand";

	public IReadOnlyList<ToolOption> Options => [Resource, From, To, FixModes.Option];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) => new ConvertStep(
		settings.Required(Resource),
		LayoutOptions.Parse(settings, From),
		LayoutOptions.Parse(settings, To),
		FixModes.From(settings));
}
