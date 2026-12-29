using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Output;

namespace ZZMI_Hub.Commands;

internal sealed class ToolsCommand(ToolRegistry registry) : ICommand
{
	public string Name => "tools";

	public string Summary => "List the tools, their options and the presets that chain them";

	public string Usage => "[--json]";

	public IReadOnlyCollection<string> KnownOptions { get; } = ["json"];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>();

	public int Run(CommandArgs args)
	{
		if (args.Flag("json"))
		{
			Terminal.Line(HubApi.ToolsJson());
			return 0;
		}

		foreach (var tool in registry.Listed)
		{
			Terminal.Line($"{tool.Id}{(tool.ChangesFiles ? "" : " (read-only)")}", ConsoleColor.White);
			Terminal.Line($"  {tool.Summary}");
			foreach (var option in tool.Options)
				Terminal.Line($"  {ToolCommand.Describe(option)}  {option.Description}{(option.Default is { } fallback ? $" (default {fallback})" : "")}", ConsoleColor.DarkGray);
		}

		foreach (var preset in registry.Presets)
		{
			Terminal.Line($"{preset.Id} = {string.Join(" → ", preset.Chain)}", ConsoleColor.White);
			Terminal.Line($"  {preset.Summary}");
		}

		return 0;
	}
}
