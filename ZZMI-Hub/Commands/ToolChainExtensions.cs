using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host;

namespace ZZMI_Hub.Commands;

internal static class ToolChainExtensions
{
	private static readonly ToolOption[] HostOptions =
	[
		new("dry-run", "Report what would change without writing"),
		new("no-backup", "Do not keep the originals of changed files"),
		new("refresh-backups", "Replace the .back files of every mod this run changes with its files as they are now"),
		new("include-disabled", "Also process files XXMI ignores (DISABLED prefix)"),
		new("mod", "Only process this mod (its .ini, relative to the folder); repeat for several", ToolOptionKind.Text),
		new("data", "Fixer data file to use", ToolOptionKind.Text),
		new("verbose", "Show every detail of what the tools did"),
		new("json", "Print the report as JSON, for other programs"),
	];

	internal static IReadOnlySet<string> ValuedOf(this IReadOnlyList<ITool> chain) =>
		chain.Accepted().Where(o => o.Option.Kind != ToolOptionKind.Flag).Select(o => o.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

	internal static IEnumerable<(string Name, ToolOption Option)> Accepted(this IReadOnlyList<ITool> chain) =>
		chain.AllOptions().Select(o => (o.Name, o))
			.Concat(chain.SelectMany(t => t.Options.Select(o => ($"{t.Id}.{o.Name}", o))));

	internal static IEnumerable<ToolOption> AllOptions(this IReadOnlyList<ITool> chain) =>
		HostOptions.Concat(chain.SelectMany(t => t.Options)).DistinctBy(o => o.Name, StringComparer.OrdinalIgnoreCase);

	internal static int ExitCode(this RunResult run) =>
		run.Result is not { } result ? 1
		: result.Mods.Any(m => m.Report.Entries.Any(e => e.Level == ReportLevel.Error)) ? 2
		: 0;
}
