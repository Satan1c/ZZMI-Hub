using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.DhashFilter;

public sealed class DhashFilterTool : ITool
{
	public string Id => ToolIds.Dhash;

	public string Summary => "Turn SlotFix and fixed-slot texture lines into XXMI texture filters, which find the original texture by its dhash";

	public IReadOnlyList<ToolOption> Options => [];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) => new DhashFilterStep(OptionalFixerData.Of(services));
}
