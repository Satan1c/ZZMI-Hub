using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.VisualTree;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Desktop.Controls;
using ZZMI_Hub.Gui.Desktop.Views;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class LayoutTests : IDisposable
{
	private const double Tolerance = 1;
	private static readonly HubSettings Lowest = new() { Window = new WindowSettings { Width = 1180, Height = 1 } };

	private readonly Hub _hub = new();

	public static TheoryData<string> Themes => [.. AppThemes.Shipped];

	public void Dispose() => _hub.Dispose();

	private static IEnumerable<T> Within<T>(Visual parent) where T : Visual => parent.GetVisualDescendants().OfType<T>();

	private static double SpareHeight(AppWindow window, double width)
	{
		window.View.Width = width;
		window.Settle();
		var header = window.View.FindControl<Grid>("Header")!;

		return header.Bounds.Height - header.Children.Max(child => child.Bounds.Bottom);
	}

	private static ToggleButton ListArrow(AppWindow window)
	{
		foreach (var options in Within<Expander>(window.View))
			options.IsExpanded = true;

		window.Settle();

		return Within<ToggleButton>(Within<ComboBox>(window.View).First()).Single();
	}

	private static bool Moves(Button button, string state)
	{
		((IPseudoClasses)button.Classes).Set(state, true);

		// The value itself is still at the start of its transition.
		return button.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault() is { Value.IsIdentity: false };
	}

	[Theory]
	[MemberData(nameof(Themes))]
	public Task The_text_of_a_field_is_in_its_middle(string theme) => AppWindow.Open(new HubSettings { Theme = theme }, window =>
	{
		var field = window.View.FindControl<TextBox>("PathBox")!;
		field.Text = _hub.Mods;
		window.Settle();

		var text = Within<TextPresenter>(field).Single();
		var middle = text.TranslatePoint(new Point(0, text.TextLayout.Height / 2), field)!.Value.Y;

		Assert.InRange(middle, field.Bounds.Height / 2 - Tolerance, field.Bounds.Height / 2 + Tolerance);
	});

	[Fact]
	public Task The_header_has_no_spare_space_in_any_width() => AppWindow.Open(new HubSettings(), window =>
	{
		Assert.InRange(SpareHeight(window, MainWindow.NarrowWidth - 1), 0, Tolerance);
		Assert.InRange(SpareHeight(window, MainWindow.NarrowWidth), 0, Tolerance);
	});

	[Theory]
	[MemberData(nameof(Themes))]
	public Task The_arrow_of_a_list_has_no_shadow_of_its_own(string theme) =>
		AppWindow.Open(new HubSettings { Theme = theme, Tools = ["format"] }, window =>
			Assert.Equal(default, Within<ContentPresenter>(ListArrow(window)).First().BoxShadow));

	[Theory]
	[InlineData(":pointerover")]
	[InlineData(":pressed")]
	public Task Buttons_move_under_the_pointer_and_the_arrow_of_a_list_does_not(string state) =>
		AppWindow.Open(new HubSettings { Theme = "street", Tools = ["format"] }, window =>
		{
			var tool = Within<ToggleButton>(window.View).First(button => button.Classes.Contains("tool"));

			Assert.True(Moves(Within<Button>(window.View).First(button => button.Content is "Analyze"), state));
			Assert.True(Moves(tool, state));
			Assert.False(Moves(ListArrow(window), state));
		});

	[Fact]
	public Task A_code_line_wider_than_the_window_can_be_scrolled_to_its_end() => OpenWideCode((_, code, scroller) =>
	{
		scroller.Offset = new Vector(scroller.Extent.Width, 0);
		scroller.UpdateLayout();
		var end = code.TranslatePoint(new Point(code.TextLayout.Width, 0), scroller)!.Value.X;

		Assert.InRange(end, 1, scroller.Viewport.Width);
	});

	[Fact]
	public Task The_wheel_over_a_wide_code_line_scrolls_the_report() => OpenWideCode((window, code, scroller) =>
	{
		var report = scroller.FindAncestorOfType<ScrollViewer>()!;
		report.ScrollToEnd();
		window.Settle();
		var before = report.Offset.Y;

		window.View.MouseWheel(scroller.TranslatePoint(new Point(20, 10), window.View)!.Value, new Vector(0, 1));

		Assert.InRange(report.Offset.Y, 0, before - 1);
	});

	private Task OpenWideCode(Action<AppWindow, CodeText, ScrollViewer> test) => AppWindow.Open(Lowest, async window =>
	{
		File.AppendAllText(_hub.AddMod("Vega"), $"\n[TextureOverride{new string('A', 200)}]\nhash = 12345678\n");
		window.Model.Path = _hub.Mods;
		await window.Model.ResourcesRefresh;
		await window.Model.AnalyzeCommand.ExecuteAsync(null);

		window.Model.Analysis!.ShowQuiet = true;
		window.Model.Analysis.Mods[0].IsExpanded = true;
		window.Settle();

		var code = Within<CodeText>(window.View).MaxBy(text => text.TextLayout.Width)!;
		var scroller = code.FindAncestorOfType<ScrollViewer>()!;
		Assert.True(code.TextLayout.Width > scroller.Viewport.Width, "The line fits, so the test shows nothing");

		test(window, code, scroller);
	});
}
