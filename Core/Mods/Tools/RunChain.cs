namespace ZZMI_Hub.Core.Mods.Tools;

public sealed record RunChain(IReadOnlyList<string> Tools)
{
	public static bool Includes(ToolServices services, string tool) =>
		services.Find<RunChain>()?.Tools.Contains(tool, StringComparer.OrdinalIgnoreCase) ?? false;
}
