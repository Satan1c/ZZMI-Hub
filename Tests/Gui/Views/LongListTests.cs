using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.Desktop.Views.Reports;
using ZZMI_Hub.Gui.ViewModels.Analysis;
using ZZMI_Hub.Gui.ViewModels.Results;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class LongListTests
{
	private const int Mods = 300;
	private const int EntriesOfOne = 4000;
	private const int MostRowControls = 80;
	private const int LowHeight = 200;

	private static ApiEntry Entry(int line) => SampleReports.Entry(ReportLevel.Warning, line: line, subject: $"Hair{line}");

	private static RunReportViewModel Report() => SampleReports.Run(
	[
		SampleReports.Mod("Large", [.. Enumerable.Range(1, EntriesOfOne).Select(line => Entry(line))]),
		.. Enumerable.Range(0, Mods).Select(i => SampleReports.Mod($"Small{i}", Entry(1), Entry(2))),
	]);

	private static Task Show<TView>(object model, Action<Page> test) where TView : Control, new() => HeadlessApp.Run(() =>
	{
		var window = new Window { Width = 700, Height = 600, Content = new TView { DataContext = model } };
		window.Show();
		test(new Page(window));
		window.Close();

		return Task.CompletedTask;
	});

	private static Task ShowReport(RunReportViewModel report, Action<Page> test) => Show<ResultsView>(report, test);

	[Fact]
	public Task A_report_with_thousands_of_entries_has_controls_only_for_the_rows_near_the_screen() => ShowReport(Report(), page =>
	{
		foreach (var share in new[] { 0, 0.5, 1 })
		{
			page.ScrollTo(share);

			Assert.InRange(page.Rows.Count, 5, MostRowControls);
		}

		Assert.Contains(page.Rows, row => row is EntryRow { IsLast: true });
	});

	[Fact]
	public Task A_low_window_has_controls_only_for_the_rows_near_the_screen() => ShowReport(Report(), page =>
	{
		page.View.Height = LowHeight;
		page.Settle();

		Assert.True(page.Scroller.Viewport.Height > LowHeight);
		Assert.InRange(page.Rows.Count, 2, MostRowControls);
	});

	[Fact]
	public Task A_low_window_opens_a_report_with_an_error_at_the_error() => ShowReport(Report(), page =>
	{
		page.View.Height = LowHeight;
		page.Settle();
		var whole = page.Scroller.FindAncestorOfType<ScrollViewer>()!;
		whole.Offset = new Vector(0, 5000);

		var mod = SampleReports.Mod("Failed", [.. Enumerable.Range(1, Mods).Select(Entry)]);
		var failed = new ApiRunReport { Error = ApiMessage.From(Message.Of(MessageCode.NoTools)), Mods = [mod] };
		((Control)page.View.Content!).DataContext = new RunReportViewModel(failed, SampleReports.Root);
		page.Settle();

		Assert.Equal(0, whole.Offset.Y);
	});

	[Fact]
	public Task An_analysis_of_thousands_of_mods_has_controls_only_for_the_rows_near_the_screen()
	{
		var problem = SampleReports.Problem(DiagnosticSeverity.Warning, 1);
		var mods = Enumerable.Range(0, EntriesOfOne).Select(i => SampleReports.Ini($"Mod{i}", problem));
		var analysis = new AnalysisViewModel(new ApiAnalysisReport { Mods = [.. mods] }, SampleReports.Root);

		return Show<AnalysisView>(analysis, page =>
		{
			Assert.InRange(page.Rows.Count, 5, MostRowControls);

			page.ScrollTo(1);

			Assert.InRange(page.Rows.Count, 5, MostRowControls);
			Assert.Contains(analysis.Mods[^1], page.Rows);
		});
	}

	[Fact]
	public Task A_header_takes_its_entries_away_and_back_where_it_stands() => ShowReport(Report(), page =>
	{
		var header = page.View.GetVisualDescendants().OfType<Expander>().First();
		var before = page.Rows;

		header.IsExpanded = false;
		page.Settle();
		Assert.All(page.Rows.Take(2), row => Assert.IsType<ModRow>(row));

		header.IsExpanded = true;
		page.Settle();
		Assert.Equal(before, page.Rows);
	});

	[Fact]
	public Task A_filter_keeps_the_place_on_the_page()
	{
		var report = Report();

		return ShowReport(report, page =>
		{
			page.Scroller.Offset = new Vector(0, 5000);
			page.Settle();

			report.Search = "Hair";
			page.Settle();

			Assert.Equal(5000, page.Scroller.Offset.Y);
			Assert.InRange(page.Rows.Count, 5, MostRowControls);
		});
	}

	[Fact]
	public Task Tab_goes_through_all_rows_in_order_and_back()
	{
		var silent = Enumerable.Range(1, 100).Select(line => SampleReports.Entry(ReportLevel.Warning, line: line, subject: null));
		var report = SampleReports.Run(
			SampleReports.Mod("Silent", [Entry(1), .. silent]),
			SampleReports.Mod("Long", [.. Enumerable.Range(1, 60).Select(line => Entry(line))]));
		string[] all = ["Silent", "Hair1", "Long", .. Enumerable.Range(1, 60).Select(line => $"Hair{line}")];

		return ShowReport(report, page =>
		{
			page.View.GetVisualDescendants().OfType<ToggleButton>().First(b => b.Name == "ExpanderHeader").Focus();

			Assert.Equal(all, Walk(page, RawInputModifiers.None, all.Length));
			Assert.Equal(all.Reverse(), Walk(page, RawInputModifiers.Shift, all.Length));
		});
	}

	[Fact]
	public Task A_selected_text_stays_selected_when_its_row_is_scrolled_away_and_back() => ShowReport(Report(), page =>
	{
		var text = page.View.GetVisualDescendants().OfType<SelectableTextBlock>().First(t => t.Text == "Hair1");
		text.Focus();
		text.SelectAll();

		page.ScrollTo(0.5);
		page.ScrollTo(0);

		Assert.Same(text, page.View.FocusManager!.GetFocusedElement());
		Assert.Equal("Hair1", text.SelectedText);
	});

	private static List<string> Walk(Page page, RawInputModifiers modifiers, int count)
	{
		List<string> names = [NameOf(page)];
		for (var presses = 0; names.Count < count && presses < count * 3; presses++)
		{
			page.View.KeyPressQwerty(PhysicalKey.Tab, modifiers);
			page.Settle();
			if (NameOf(page) is var name && name != names[^1])
				names.Add(name);
		}

		return names;
	}

	private static string NameOf(Page page) => (page.View.FocusManager!.GetFocusedElement() as Control)?.DataContext switch
	{
		ModRow mod => Path.GetDirectoryName(mod.Mod.Name)!,
		EntryViewModel entry => entry.Subject,
		var other => $"outside: {other}",
	};

	private sealed class Page
	{
		public Page(Window view)
		{
			View = view;
			Settle();
			Scroller = view.GetVisualDescendants().OfType<RowList>().Single().FindAncestorOfType<ScrollViewer>()!;
		}

		public Window View { get; }

		public ScrollViewer Scroller { get; }

		public List<object?> Rows => [.. RowControls.OrderBy(row => row.Bounds.Top).Select(row => row.DataContext)];

		private IEnumerable<Control> RowControls =>
			View.GetVisualDescendants().OfType<VirtualizingStackPanel>().Single().Children.Where(row => row.IsVisible);

		public void ScrollTo(double share)
		{
			Scroller.Offset = new Vector(0, (Scroller.Extent.Height - Scroller.Viewport.Height) * share);
			Settle();
		}

		public void Settle()
		{
			Dispatcher.UIThread.RunJobs();
			View.UpdateLayout();
		}
	}
}
