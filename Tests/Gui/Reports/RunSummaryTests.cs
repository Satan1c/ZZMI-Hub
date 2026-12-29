using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Results;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Reports;

[Trait("Area", "Gui")]
public sealed class RunSummaryTests
{
	[Fact]
	public void A_run_that_wrote_says_how_many_files_and_backups() =>
		Assert.Equal(
			Wording.Of(MessageCode.RunWrittenBacked, "2", "1"),
			Summary(new ApiRunReport { Written = ["a", "b"], BackedUp = ["a.bak"] }));

	[Fact]
	public void A_run_without_backups_does_not_mention_them() =>
		Assert.Equal(Wording.Of(MessageCode.RunWritten, "1"), Summary(new ApiRunReport { Written = ["a"] }));

	[Fact]
	public void A_dry_run_says_what_it_would_write() =>
		Assert.Equal(Wording.Of(MessageCode.RunDryRun, "1"), Summary(new ApiRunReport { DryRun = true, Written = ["a"] }));

	[Fact]
	public void A_check_counts_its_warnings_and_errors() =>
		Assert.Equal(
			Wording.Of(MessageCode.RunChecked, "1", "1", "1"),
			Summary(new ApiRunReport { ReadOnly = true, Mods = [Troubled] }));

	[Fact]
	public void A_run_that_failed_everywhere_is_not_called_nothing_to_do() =>
		Assert.Equal(Wording.Of(MessageCode.RunChecked, "1", "1", "1"), Summary(new ApiRunReport { Mods = [Troubled] }));

	[Fact]
	public void The_data_and_the_mods_found_are_rows_of_their_own_and_other_notes_are_kept()
	{
		var report = new RunReportViewModel(new ApiRunReport
		{
			Notes = ApiMessage.From(
			[
				Message.Of(MessageCode.FixerDataUsed, "/data/fixer.bin", 146, "github:owner/repo@2ca12d8", "2026-10-10"),
				Message.Of(MessageCode.IniFilesChosen, 3, 74, SampleReports.Root),
				Message.Of(MessageCode.NoTools),
			]),
		}, SampleReports.Root);

		Assert.Equal(["146", "3 of 74"], report.Rows.Select(r => r.Value));
		Assert.Equal([Wording.Of(MessageCode.NoTools)], report.Notes);
	}

	[Fact]
	public void Several_unexpected_failures_ask_once_for_a_report()
	{
		var failure = SampleReports.Entry(ReportLevel.Error, MessageCode.UnexpectedFailure);

		var report = SampleReports.Run(SampleReports.Mod("One", failure), SampleReports.Mod("Two", failure));

		Assert.Equal([Wording.Of(MessageCode.UnexpectedFailureHint)], report.Notes);
	}

	private static ApiModReport Troubled => SampleReports.Mod("One", SampleReports.Entry(ReportLevel.Error), SampleReports.Entry(ReportLevel.Warning));

	private static string Summary(ApiRunReport report) => new RunReportViewModel(report, SampleReports.Root).Summary;
}
