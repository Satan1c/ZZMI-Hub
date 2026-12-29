using System.Text.Json;
using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Output;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Commands;

internal sealed class ToolCommand(string name, string summary, IReadOnlyList<ITool> tools, IReadOnlyDictionary<string, string>? defaults = null) : ICommand
{
	public string Name => name;

	public string Summary => summary;

	public string Usage => "[path] " + string.Join(' ', tools.AllOptions().Select(Describe));

	public IReadOnlyCollection<string> KnownOptions => [.. tools.Accepted().Select(o => o.Name)];

	public IReadOnlySet<string> ValuedOptions => tools.ValuedOf();

	public int Run(CommandArgs args)
	{
		if (args.Flag("no-backup") && args.Flag("refresh-backups"))
		{
			Terminal.Error(Wording.Sentence(MessageCode.OptionsConflict, "--no-backup", "--refresh-backups"));
			return 1;
		}

		var run = ToolRunner.Run(new RunRequest
		{
			Path = args.Path,
			Tools = tools,
			Settings = args.ToSettings().WithDefaults(defaults),
			DryRun = args.Flag("dry-run"),
			Backup = !args.Flag("no-backup"),
			RefreshBackups = args.Flag("refresh-backups"),
			IncludeDisabled = args.Flag("include-disabled"),
			Mods = args.Mods(),
			DataPath = args.Option("data"),
		});

		return args.Flag("json") ? ReportJson(run) : Report(run, args.Flag("verbose"));
	}

	internal static string Describe(ToolOption option) => option.Kind switch
	{
		ToolOptionKind.Choice => $"[--{option.Name} {string.Join('|', option.Choices ?? [])}]",
		ToolOptionKind.Text => $"[--{option.Name} <value>]",
		ToolOptionKind.Resource => $"[--{option.Name} <ResourceName>]",
		ToolOptionKind.Layout => $"[--{option.Name} \"SEMANTIC0:FORMAT, ...\"]",
		ToolOptionKind.Mapping => $"[--{option.Name} \"12=4, 13=5\"]",
		_ => $"[--{option.Name}]",
	};

	private static int ReportJson(RunResult run)
	{
		var report = ApiRunReport.From(run);
		Terminal.Line(JsonSerializer.Serialize(report, ApiJson.Default.ApiRunReport));
		Terminal.Causes(report.Mods.SelectMany(mod => mod.Entries).Select(entry => entry.Message));

		return run.ExitCode();
	}

	private static int Report(RunResult run, bool verbose)
	{
		foreach (var note in run.Notes)
			Terminal.Line(Language.Current.Sentence(note), ConsoleColor.DarkGray);

		if (run.Result is not { } result)
		{
			Terminal.Error(Language.Current.Sentence(run.Error!));
			if (run.Error!.Code == MessageCode.NoFixerData)
				Terminal.Error(Wording.Sentence(MessageCode.NoFixerDataCliHint));

			return 1;
		}

		ReportPrinter.Print(result, verbose, showDryRun: result.DryRun && !run.ReadOnly);
		return run.ExitCode();
	}
}
