using System.Text.Json;
using ZZMI_Hub.Cli;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Output;

namespace ZZMI_Hub.Commands;

internal sealed class AnalyzeCommand : ICommand
{
	public string Name => "analyze";

	public string Summary => "Analyze mods and print the report as JSON, for other programs";

	public string Usage => "[path] [--include-disabled] [--mod <name>]... [--no-identify] [--data <file>]";

	public IReadOnlyCollection<string> KnownOptions { get; } = ["include-disabled", "mod", "no-identify", "data"];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>(["data", "mod"]);

	public int Run(CommandArgs args)
	{
		var report = HubApi.Analyze(new ApiAnalyzeRequest
		{
			Path = args.Path,
			IncludeDisabled = args.Flag("include-disabled"),
			Mods = args.Mods(),
			Identify = !args.Flag("no-identify"),
			DataPath = args.Option("data"),
		});

		Terminal.Line(JsonSerializer.Serialize(report, ApiJson.Default.ApiAnalysisReport));
		Terminal.Causes(report.Mods.SelectMany(mod => mod.Diagnostics).Select(diagnostic => diagnostic.Message));

		return report.Error is null ? 0 : 1;
	}
}
