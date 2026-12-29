using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Output;

namespace ZZMI_Hub.Commands;

internal sealed class RunCommand(ToolRegistry registry) : ICommand
{
	public string Name => "run";

	public string Summary => "Run several tools and presets, always in pipeline order, e.g. `run split,hash,lint`";

	public string Usage => "<tool,tool,...> [path] [options of those tools]";

	public IReadOnlyCollection<string>? KnownOptions => null;

	public IReadOnlySet<string> ValuedOptions => registry.Tools.ValuedOf();

	public int Run(CommandArgs args)
	{
		if (args.Positional.Count == 0)
		{
			Terminal.Error(ToolsHint(MessageCode.NoTools));
			return 1;
		}

		var chain = registry.Chain(args.Positional[0].Split(',', '+').Select(n => n.Trim()).Where(n => n.Length > 0));
		if (chain.Unknown.Count > 0)
		{
			Terminal.Error(ToolsHint(MessageCode.UnknownTools, string.Join(", ", chain.Unknown)));
			return 1;
		}

		args.Positional.RemoveAt(0);
		return CommandLine.Execute(new ToolCommand(Name, Summary, chain.Tools, chain.Defaults), args);
	}

	private static string ToolsHint(MessageCode code, params object[] args) =>
		$"{Wording.Sentence(code, args)} {Wording.Sentence(MessageCode.ToolsCliHint)}";
}
