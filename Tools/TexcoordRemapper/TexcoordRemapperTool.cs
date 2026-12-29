using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;

namespace ZZMI_Hub.Tools.TexcoordRemapper;

public sealed class TexcoordRemapperTool : ITool
{
	public static readonly ToolOption Manual = new("manual", "Convert one Texcoord buffer by hand, for what the fixer data does not cover");
	public static readonly ToolOption Resource = new("resource", "The Texcoord buffer to convert", ToolOptionKind.Resource) { Requires = "manual", Buffer = BufferKind.Texcoord };
	public static readonly ToolOption From = new("from", "The layout the buffer is in now", ToolOptionKind.Layout) { Requires = "resource", Fill = LayoutFill.Source };
	public static readonly ToolOption To = new("to", "The layout the game reads; add or remove TEXCOORDs here", ToolOptionKind.Layout) { Requires = "resource", Fill = LayoutFill.Target };

	public string Id => ToolIds.Texcoord;

	public string Summary => "Convert Texcoord buffers to the latest layout, from the fixer data or by hand";

	public IReadOnlyList<ToolOption> Options => [Manual, Resource, From, To, FixModes.Option];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) => settings.Flag(Manual.Name)
		? new ConvertStep(settings.Required(Resource), LayoutOptions.Parse(settings, From), LayoutOptions.Parse(settings, To), FixModes.From(settings), Id)
		: new TexcoordRemapStep(services.Require<FixerIndex>(), FixModes.From(settings));
}
