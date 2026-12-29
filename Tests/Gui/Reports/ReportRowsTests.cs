using System.Collections.Specialized;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Results;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Reports;

[Trait("Area", "Gui")]
public sealed class ReportRowsTests
{
	[Fact]
	public void A_mod_that_needs_attention_starts_with_its_entries_below_it()
	{
		var rows = Rows(Mod("Warned", ReportLevel.Warning, ReportLevel.Change), Mod("Changed", ReportLevel.Change));

		Assert.Equal(["Warned", "Warning", "Change last", "Changed"], rows.Select(Text));
	}

	[Fact]
	public void A_mod_takes_all_its_entries_in_and_out_with_one_event()
	{
		var rows = Rows(Mod("Warned", ReportLevel.Warning, ReportLevel.Change), Mod("Changed", ReportLevel.Change, ReportLevel.Info));
		List<(NotifyCollectionChangedAction Action, int Count)> events = [];
		rows.CollectionChanged += (_, e) => events.Add((e.Action, (e.NewItems ?? e.OldItems)!.Count));

		rows.OfType<ModRow>().First().IsExpanded = false;
		rows.OfType<ModRow>().Last().IsExpanded = true;

		Assert.Equal(["Warned", "Changed", "Change", "Info last"], rows.Select(Text));
		Assert.Equal([(NotifyCollectionChangedAction.Remove, 2), (NotifyCollectionChangedAction.Add, 2)], events);
	}

	[Fact]
	public void A_mod_without_entries_opens_alone()
	{
		var report = SampleReports.Run(SampleReports.Mod("Empty"));
		report.ShowQuiet = true;
		var mod = Assert.IsType<ModRow>(Assert.Single(report.ShownRows));

		mod.IsExpanded = true;

		Assert.False(mod.IsOpen);
		Assert.Single(report.ShownRows);
	}

	[Fact]
	public void A_filter_leaves_only_the_rows_that_match()
	{
		var report = SampleReports.Run(Mod("Warned", ReportLevel.Warning, ReportLevel.Change), Mod("Changed", ReportLevel.Change));

		report.Levels.Single(l => l.Level == ReportLevel.Change).IsOn = false;

		Assert.Equal(["Warned", "Warning last"], report.ShownRows.Select(Text));
	}

	private static ApiModReport Mod(string name, params ReportLevel[] levels) =>
		SampleReports.Mod(name, [.. levels.Select(level => SampleReports.Entry(level))]);

	private static ReportRows Rows(params ApiModReport[] mods) => SampleReports.Run(mods).ShownRows;

	private static string Text(object row) => row switch
	{
		ModRow mod => Path.GetDirectoryName(mod.Mod.Name)!,
		EntryRow entry => entry.Entry.Level + (entry.IsLast ? " last" : ""),
		_ => throw new ArgumentException("Not a row of a report.", nameof(row)),
	};
}
