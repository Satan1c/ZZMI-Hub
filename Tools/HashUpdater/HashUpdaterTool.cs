using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.HashUpdater;

public sealed class HashUpdaterTool : ITool
{
	public string Id => ToolIds.Hash;

	public string Summary => "Update hashes and part index ranges to the latest game version";

	public IReadOnlyList<ToolOption> Options => [];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) => new HashUpdateStep(services.Require<FixerIndex>(), RunChain.Includes(services, ToolIds.SlotFix));
}
