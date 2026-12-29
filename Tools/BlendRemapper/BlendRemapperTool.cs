using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.BlendRemapper;

public sealed class BlendRemapperTool : ITool
{
	public const string ZzzBlend = "BLENDWEIGHTS0:R32G32B32A32_FLOAT, BLENDINDICES0:R32G32B32A32_UINT";

	public static readonly ToolOption Manual = new("manual", "Remap one Blend buffer's bones (vertex groups) by hand, for what the fixer data does not cover");
	public static readonly ToolOption Resource = new("resource", "The Blend buffer to remap", ToolOptionKind.Resource) { Requires = "manual", Buffer = BufferKind.Blend };
	public static readonly ToolOption Map = new("map", "Old bone → new bone, e.g. 12=4, 13=5; bones left out keep their number", ToolOptionKind.Mapping) { Requires = "resource" };
	public static readonly ToolOption Layout = new("layout", "The Blend buffer's layout", ToolOptionKind.Layout, ZzzBlend) { Requires = "resource", Fill = LayoutFill.Source };

	public static readonly ToolOption Mode = FixModes.Option with { Requires = "!manual" };

	public string Id => ToolIds.Blend;

	public string Summary => "Remap Blend buffers to the latest bone palette, from the fixer data or by hand; used alone, it also updates the hashes of what it remapped";

	public IReadOnlyList<ToolOption> Options => [Manual, Resource, Map, Layout, Mode];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) => settings.Flag(Manual.Name)
		? ByHand(settings)
		: new BlendRemapStep(services.Require<FixerIndex>(), FixModes.From(settings), !RunChain.Includes(services, ToolIds.Hash));

	private static BoneRemapStep ByHand(ToolSettings settings) =>
		new(settings.Required(Resource), settings.Parsed(Map, BoneMap.Parse), LayoutOptions.Parse(settings, Layout));
}
