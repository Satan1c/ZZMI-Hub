using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.ComponentSplitter;

public sealed class ComponentSplitterTool : ITool
{
	public string Id => ToolIds.Split;

	public string Summary => "Carry mods across component splits (Jane 2.5, Belle 3.0, ...)";

	public IReadOnlyList<ToolOption> Options => [];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) => new ComponentSplitStep(services.Require<FixerIndex>(), RunChain.Includes(services, ToolIds.SlotFix));
}
