using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Output;

internal static class ReportPrinter
{
	public static void Print(PipelineResult result, bool verbose, bool showDryRun)
	{
		foreach (var mod in result.Mods)
			PrintMod(mod, verbose);

		PrintSummary(result, showDryRun);
	}

	private static void PrintMod(ModContext mod, bool verbose)
	{
		var entries = mod.Report.Entries.Where(e => verbose || e.Level != ReportLevel.Detail).ToList();
		if (entries.Count == 0)
			return;

		Terminal.Line();
		Terminal.Line(mod.Name, ConsoleColor.White);
		foreach (var entry in entries)
		{
			Terminal.Write($"  {Badge(entry.Level)} ", Color(entry.Level));
			Terminal.Line($"[{entry.Step}] {Where(entry.Subject)}{Language.Current.Format(entry.Message)}");
			Terminal.Cause(entry.Message.Exception);
		}
	}

	private static void PrintSummary(PipelineResult result, bool showDryRun)
	{
		var entries = result.Mods.SelectMany(m => m.Report.Entries).ToList();
		var changed = result.Mods.Count(m => m.Report.HasChanges);
		var warnings = entries.Count(e => e.Level == ReportLevel.Warning);
		var errors = entries.Count(e => e.Level == ReportLevel.Error);

		Terminal.Line();
		Terminal.Line(Wording.Sentence(MessageCode.RunModsSummary, result.Mods.Count, changed, warnings, errors),
			errors > 0 ? ConsoleColor.Red : warnings > 0 ? ConsoleColor.Yellow : ConsoleColor.Green);

		if (showDryRun)
			Terminal.Line(Wording.Sentence(MessageCode.RunDryRun, result.Written.Count), ConsoleColor.Cyan);
		else if (result.Written.Count > 0)
			Terminal.Line(result.BackedUp.Count > 0
				? Wording.Sentence(MessageCode.RunWrittenBacked, result.Written.Count, result.BackedUp.Count)
				: Wording.Sentence(MessageCode.RunWritten, result.Written.Count));

		if (entries.Any(e => e.Message.Code == MessageCode.UnexpectedFailure))
			Terminal.Line(Wording.Sentence(MessageCode.UnexpectedFailureHint));
	}

	private static string Where(ReportSubject? subject) => subject switch
	{
		null => "",
		{ Name: "" } => $"line {subject.Line}: ",
		{ Line: > 0 } => $"{subject.Name} (line {subject.Line}): ",
		_ => $"{subject.Name}: ",
	};

	private static string Badge(ReportLevel level) => level switch
	{
		ReportLevel.Change => "+",
		ReportLevel.Warning => "!",
		ReportLevel.Error => "x",
		ReportLevel.Detail => ".",
		_ => "-",
	};

	private static ConsoleColor Color(ReportLevel level) => level switch
	{
		ReportLevel.Change => ConsoleColor.Green,
		ReportLevel.Warning => ConsoleColor.Yellow,
		ReportLevel.Error => ConsoleColor.Red,
		ReportLevel.Detail => ConsoleColor.DarkGray,
		_ => ConsoleColor.Gray,
	};
}
