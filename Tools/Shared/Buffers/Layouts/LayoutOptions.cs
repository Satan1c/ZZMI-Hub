using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Tools.Shared.Buffers.Layouts;

public static class LayoutOptions
{
	public static VertexLayout Parse(ToolSettings settings, ToolOption option) => settings.Parsed(option, LayoutSpec.Parse);
}
