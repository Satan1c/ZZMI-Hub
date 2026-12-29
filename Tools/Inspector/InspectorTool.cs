using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Inspector;

public sealed class InspectorTool : ITool
{
	public string Id => ToolIds.Info;

	public string Summary => "Analyze mods: identify them and show what fixing them would involve";

	public IReadOnlyList<ToolOption> Options => [];

	public bool ChangesFiles => false;

	public IModStep Create(ToolServices services, ToolSettings settings) => new DescribeStep(services.Require<FixerIndex>());
}
