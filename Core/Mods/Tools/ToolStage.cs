using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Tools;

public sealed record ToolStage(string Name, ITool Tool, Func<ToolServices, ToolSettings, IModStep> Create)
{
	public ToolStage(ITool tool) : this(tool.Id, tool, tool.Create)
	{
	}
}
