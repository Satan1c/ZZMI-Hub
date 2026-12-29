using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Results;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Reports;

[Trait("Area", "Gui")]
public sealed class EntryTests
{
	[Fact]
	public void The_same_message_several_times_is_one_row_with_a_count_and_all_its_lines()
	{
		var row = Assert.Single(Rows(Warning(4), Warning(9), Warning(9)));

		Assert.Equal(3, row.Count);
		Assert.Equal([4, 9], row.Lines);
	}

	[Fact]
	public void Lines_in_a_row_show_as_a_range()
	{
		var row = Assert.Single(Rows(Warning(4), Warning(5), Warning(6), Warning(9)));

		Assert.Equal("lines 4-6, 9", row.Location);
	}

	[Fact]
	public void Messages_that_differ_keep_their_own_rows()
	{
		var rows = Rows(
			Warning(1),
			Warning(1) with { Subject = "TextureOverrideHair" },
			Warning(1) with { Level = ReportLevel.Error },
			Warning(1) with { Step = "split" },
			Warning(1) with { Message = ApiMessage.From(Message.Of(MessageCode.LayoutNotWorkedOut)) });

		Assert.Equal(5, rows.Count);
	}

	[Fact]
	public void A_message_about_a_whole_line_starts_with_its_place()
	{
		var row = Assert.Single(Rows(Warning(12)));

		Assert.Equal("line 12", row.Location);
		Assert.StartsWith("line 12: ", row.MessagePlain);
	}

	[Fact]
	public void Marks_around_code_become_code_and_never_show()
	{
		var entry = Warning(0) with { Message = ApiMessage.From(Message.Of(MessageCode.PathMissing, "`Hair.buf`")) };

		var row = Assert.Single(Rows(entry));

		Assert.Contains(row.Spans, s => s is { Text: "Hair.buf", IsCode: true });
		Assert.DoesNotContain("`", row.MessagePlain);
	}

	[Fact]
	public void A_mod_counts_its_changes_warnings_and_errors()
	{
		var report = SampleReports.Run(SampleReports.Mod("One",
			SampleReports.Entry(ReportLevel.Change), SampleReports.Entry(ReportLevel.Error), SampleReports.Entry(ReportLevel.Warning, step: "a"),
			SampleReports.Entry(ReportLevel.Warning, step: "b")));

		var mod = Assert.Single(report.Mods);
		Assert.Equal((1, 2, 1), (mod.Changes, mod.Warnings, mod.Errors));
		Assert.True(mod.NeedsAttention);
	}

	[Fact]
	public void A_mod_opens_its_folder()
	{
		string? opened = null;
		var mod = Path.Combine(Path.GetTempPath(), "One", SampleMod.FileName);
		var report = new RunReportViewModel(new ApiRunReport { Mods = [new ApiModReport(mod, [])] }, Path.GetTempPath(), folder => opened = folder);

		report.Mods.Single().Folder.OpenCommand.Execute(null);

		Assert.Equal(Path.GetDirectoryName(mod), opened);
	}

	private static ApiEntry Warning(int line) => SampleReports.Entry(ReportLevel.Warning, line: line);

	private static IReadOnlyList<EntryViewModel> Rows(params ApiEntry[] entries) => SampleReports.Run(SampleReports.Mod("One", entries)).Mods.Single().Entries;
}
