using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Desktop.Views;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class NarrowTests : IDisposable
{
	private static readonly HubSettings Narrow = new() { Window = new WindowSettings { Width = 700, Height = 600 } };

	private readonly Hub _hub = new();

	private static readonly double[] Widths = [1, MainWindow.NarrowWidth, 1093];

	public static TheoryData<string> Themes => [.. AppThemes.Shipped];

	public void Dispose() => _hub.Dispose();

	private static (bool Tools, bool Report) Shown(AppWindow window)
	{
		window.Settle();

		return (IsShown(window, "ToolsPane"), IsShown(window, "ReportPane"));
	}

	private static bool IsShown(AppWindow window, string pane)
	{
		var control = window.View.FindControl<Control>(pane)!;

		return control.IsEffectivelyVisible && control.Bounds.Width > 0;
	}

	private Task OpenLowest(string theme, double width, Action<AppWindow> test)
	{
		var settings = new HubSettings { Theme = theme, DataPath = _hub.Data, Tools = ["hash"], Window = new WindowSettings { Width = width, Height = 1 } };

		return AppWindow.Open(settings, async window =>
		{
			_hub.AddMod("Vega");
			_hub.AddMod("Lyra");
			window.Model.Path = _hub.Mods;
			await window.Model.ResourcesRefresh;

			await window.Model.RunCommand.ExecuteAsync(null);
			window.Settle();

			test(window);
		});
	}

	private static IEnumerable<T> InReport<T>(AppWindow window) where T : Control =>
		window.View.FindControl<Control>("ReportPane")!.GetVisualDescendants().OfType<T>();

	private static bool IsWhole(Control control) => control.GetVisualAncestors().OfType<ScrollViewer>().All(scroller =>
	{
		var bottom = control.TranslatePoint(new Point(0, control.Bounds.Height), scroller)!.Value.Y;

		return bottom >= control.Bounds.Height && bottom <= scroller.Viewport.Height;
	});

	[Fact]
	public Task A_wide_window_shows_the_tools_beside_the_report() =>
		AppWindow.Open(new HubSettings(), window => Assert.Equal((true, true), Shown(window)));

	[Fact]
	public Task A_narrow_window_shows_one_side_at_a_time() => AppWindow.Open(Narrow, window =>
	{
		Assert.Equal((true, false), Shown(window));

		window.View.FindControl<RadioButton>("ShowReport")!.IsChecked = true;

		Assert.Equal((false, true), Shown(window));
	});

	[Fact]
	public Task A_run_brings_a_narrow_window_to_the_report() => AppWindow.Open(Narrow, async window =>
	{
		window.Model.Path = _hub.AddMod("Vega");
		await window.Model.ResourcesRefresh;

		await window.Model.AnalyzeCommand.ExecuteAsync(null);

		Assert.Equal((false, true), Shown(window));
	});

	[Theory]
	[MemberData(nameof(Themes))]
	public async Task The_lowest_window_shows_two_whole_mods_of_the_report(string theme)
	{
		foreach (var width in Widths)
			await OpenLowest(theme, width, window => Assert.Equal([true, true], InReport<Expander>(window).Take(2).Select(IsWhole)));
	}

	[Theory]
	[MemberData(nameof(Themes))]
	public Task The_smallest_window_scrolls_up_to_the_filters(string theme) => OpenLowest(theme, 1, window =>
	{
		var search = InReport<TextBox>(window).First();
		Assert.False(IsWhole(search));

		search.BringIntoView();
		window.Settle();

		Assert.True(IsWhole(search));
	});

	[Fact]
	public Task The_lowest_window_fits_a_screen_of_1366x768_at_125_percent() => AppWindow.Open(new HubSettings(), window =>
	{
		const double height = 768 / 1.25;
		const double taskbar = 48;
		const double titleBar = 31;

		Assert.InRange(window.View.MinHeight, 1, height - taskbar - titleBar);
	});

	[Fact]
	public Task The_tools_keep_their_width_through_a_narrow_window() => AppWindow.Open(new HubSettings(), window =>
	{
		var tools = window.View.FindControl<Grid>("Panels")!.ColumnDefinitions[0];
		tools.Width = new GridLength(510);

		window.View.Width = 700;
		Assert.Equal((true, false), Shown(window));
		window.View.Width = 1180;

		Assert.Equal((true, true), Shown(window));
		Assert.Equal(510, tools.Width.Value);
	});
}
