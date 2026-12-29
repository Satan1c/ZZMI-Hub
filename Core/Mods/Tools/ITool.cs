using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Tools;

public interface ITool
{
	string Id { get; }

	string Summary { get; }

	IReadOnlyList<ToolOption> Options { get; }

	bool ChangesFiles { get; }

	IModStep Create(ToolServices services, ToolSettings settings);
}
