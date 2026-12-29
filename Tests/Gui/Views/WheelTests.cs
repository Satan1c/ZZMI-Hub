using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class WheelTests
{
	private static readonly Point OverTheNested = new(50, 50);
	private static readonly Vector Down = new(0, -1);

	private static Task Scroll<T>(Func<T> make, Action<Window, ScrollViewer, T> test) where T : Control => HeadlessApp.Run(() =>
	{
		var nested = make();
		var outer = new ScrollViewer { Content = new StackPanel { Children = { nested, new Border { Height = 2000 } } } };
		var window = new Window { Width = 300, Height = 300, Content = outer };
		window.Show();
		window.UpdateLayout();

		test(window, outer, nested);
		window.Close();

		return Task.CompletedTask;
	});

	private static ScrollViewer List(double height) => new() { Height = 100, Content = new Border { Height = height } };

	private static ComboBox Choices() => new() { Height = 100, Width = 200, ItemsSource = new[] { "a", "b", "c" }, SelectedIndex = 1 };

	[Fact]
	public Task The_page_stays_when_a_list_inside_it_is_scrolled_past_its_end() => Scroll(() => List(300), (window, page, list) =>
	{
		for (var notch = 0; notch < 20; notch++)
			window.MouseWheel(OverTheNested, Down);

		Assert.Equal(200, list.Offset.Y);
		Assert.Equal(0, page.Offset.Y);
	});

	[Fact]
	public Task The_page_scrolls_over_a_list_that_fits() => Scroll(() => List(50), (window, page, _) =>
	{
		window.MouseWheel(OverTheNested, Down);

		Assert.True(page.Offset.Y > 0);
	});

	[Fact]
	public Task The_wheel_over_a_closed_choice_scrolls_the_page_and_keeps_the_choice() => Scroll(Choices, (window, page, choices) =>
	{
		choices.Focus();

		window.MouseWheel(OverTheNested, Down);

		Assert.Equal(1, choices.SelectedIndex);
		Assert.True(page.Offset.Y > 0);
	});
}
