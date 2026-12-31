using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Results;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Reports;

[Trait("Area", "Gui")]
public sealed class LevelFilterTests
{
	[Fact]
	public void A_mod_with_nothing_to_look_at_shows_only_on_request()
	{
		var report = SampleReports.Run(Entry("Broken", ReportLevel.Warning), Entry("Quiet", ReportLevel.Info));
		Assert.Equal([SampleReports.NameOf("Broken")], Shown(report));
		Assert.Equal(1, report.QuietCount);
		Assert.Equal("Show the 1 .ini file with nothing to do", report.ShowQuietLabel);

		report.ShowQuiet = true;

		Assert.Equal([SampleReports.NameOf("Broken"), SampleReports.NameOf("Quiet")], Shown(report));
	}

	[Fact]
	public void A_level_turned_off_hides_its_entries_and_the_mods_left_empty()
	{
		var report = SampleReports.Run(
			SampleReports.Mod("Both", SampleReports.Entry(ReportLevel.Error), SampleReports.Entry(ReportLevel.Warning)),
			Entry("Warned", ReportLevel.Warning));

		Level(report, ReportLevel.Warning).IsOn = false;

		Assert.Equal([SampleReports.NameOf("Both")], Shown(report));
		Assert.Equal([ReportLevel.Error], report.Shown[0].ShownEntries.Select(e => e.Level));
	}

	[Fact]
	public void A_level_without_entries_cannot_be_chosen()
	{
		var report = SampleReports.Run(Entry("Broken", ReportLevel.Error));

		Assert.Equal([ReportLevel.Error], report.Levels.Where(l => l.IsAvailable).Select(l => l.Level));
	}

	[Fact]
	public void A_level_counts_every_entry_even_the_repeated_ones()
	{
		var warning = SampleReports.Entry(ReportLevel.Warning);

		var report = SampleReports.Run(SampleReports.Mod("One", warning, warning), SampleReports.Mod("Two", warning));

		Assert.Contains("3", Level(report, ReportLevel.Warning).Label);
	}

	[Fact]
	public void Filters_that_leave_nothing_say_so()
	{
		var report = SampleReports.Run(Entry("Broken", ReportLevel.Error));
		Assert.False(report.NothingMatches);

		Level(report, ReportLevel.Error).IsOn = false;

		Assert.True(report.NothingMatches);
	}

	[Theory]
	[InlineData("HAIR")]
	[InlineData("line 12")]
	[InlineData("40040")]
	[InlineData("split")]
	public void The_search_finds_an_entry_by_its_subject_line_code_and_tool(string search)
	{
		var report = SampleReports.Run(
			SampleReports.Mod("Hit", SampleReports.Entry(ReportLevel.Error, MessageCode.NoTools, 12, "TextureOverrideHair", "split")),
			SampleReports.Mod("Miss", SampleReports.Entry(ReportLevel.Error, MessageCode.LayoutNotWorkedOut, 7, "TextureOverrideBody")));

		report.Search = $" {search} ";

		Assert.Equal([SampleReports.NameOf("Hit")], Shown(report));
	}

	[Fact]
	public void The_search_keeps_to_the_levels_turned_on()
	{
		var report = SampleReports.Run(Entry("Broken", ReportLevel.Error), Entry("Warned", ReportLevel.Warning));
		Level(report, ReportLevel.Warning).IsOn = false;

		report.Search = "fix";

		Assert.Equal([SampleReports.NameOf("Broken")], Shown(report));
	}

	[Fact]
	public void The_filters_carry_over_to_the_next_report()
	{
		var first = SampleReports.Run(Entry("Broken", ReportLevel.Error));
		(first.ShowQuiet, first.Search) = (true, "Hair");
		Level(first, ReportLevel.Detail).IsOn = false;
		var next = SampleReports.Run(Entry("Broken", ReportLevel.Error));

		next.KeepFiltersOf(first);

		Assert.Equal((true, "Hair"), (next.ShowQuiet, next.Search));
		Assert.Equal([ReportLevel.Detail], next.Levels.Where(l => !l.IsOn).Select(l => l.Level));
	}

	private static ApiModReport Entry(string mod, ReportLevel level) => SampleReports.Mod(mod, SampleReports.Entry(level));

	private static LevelFilterViewModel Level(RunReportViewModel report, ReportLevel level) => report.Levels.Single(l => l.Level == level);

	private static IEnumerable<string> Shown(RunReportViewModel report) => report.Shown.Select(m => m.Name);
}
