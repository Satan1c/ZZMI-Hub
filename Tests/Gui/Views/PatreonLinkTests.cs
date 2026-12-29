using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class PatreonLinkTests
{
	private static readonly Message LongStatus = Message.Of(MessageCode.NothingToDo, string.Join(' ', Enumerable.Repeat("a-very-long-folder-name", 40)));
	private static readonly (int Width, int Height)[] Sizes = [(1180, 760), (800, 530), (560, 530)];
	private static readonly bool[] OffAndOn = [false, true];

	public static TheoryData<string> Themes => ["plain", "street", "transparent", "same-as-text", "huge-text", "all-at-once"];

	private static string Prepared(string theme) => theme switch
	{
		"transparent" => HostileTheme.Invisible(theme),
		"same-as-text" => HostileTheme.Invisible(theme, "#FFFFFF"),
		"huge-text" => HostileTheme.Huge(theme),
		"all-at-once" => HostileTheme.Everything(theme),
		_ => theme,
	};

	private static void Tab(AppWindow window) => window.View.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);

	[Fact]
	public Task The_link_leads_to_the_page_of_the_author() => AppWindow.Open(new HubSettings(), window =>
	{
		var link = new PatreonBadge(window.View).Link;

		Assert.Equal("https://www.patreon.com/c/Satan1cL", link.NavigateUri!.AbsoluteUri);
		Assert.Equal("Satan1c", AutomationProperties.GetName(link));
	});

	[Theory]
	[MemberData(nameof(Themes))]
	public Task No_theme_or_window_size_hides_the_link(string theme) => AppWindow.Open(new HubSettings { Theme = Prepared(theme) }, window =>
	{
		var badge = new PatreonBadge(window.View);
		Assert.Equal(theme, window.Model.Appearance!.Applied.Id);
		window.Model.Tell(LongStatus);

		foreach (var (width, height) in Sizes)
		{
			(window.View.Width, window.View.Height) = (width, height);

			foreach (var settings in OffAndOn)
			{
				window.Model.ShowSettings = settings;
				window.Settle();

				Assert.Equal(new Size(width, height), window.View.ClientSize);
				badge.IsWhole();
				badge.IsReadable();
			}
		}
	});

	[Fact]
	public Task The_keyboard_goes_from_the_path_through_the_page_to_the_link() => AppWindow.Open(new HubSettings(), window =>
	{
		var link = new PatreonBadge(window.View).Link;
		var page = window.View.FindControl<Control>("Panels")!;
		var visited = new List<Visual>();
		window.View.FindControl<TextBox>("PathBox")!.Focus();

		do
		{
			Tab(window);
			visited.Add((Visual)window.View.FocusManager!.GetFocusedElement()!);
		}
		while (visited[^1] != link && visited.Count < 500);

		Assert.Same(link, visited[^1]);
		Assert.Contains(visited, control => page.IsVisualAncestorOf(control));
	});

	[Fact]
	public Task The_link_shows_a_ring_only_while_the_keyboard_is_on_it() => AppWindow.Open(new HubSettings { Theme = Prepared("transparent") }, window =>
	{
		var badge = new PatreonBadge(window.View);
		Assert.False(badge.HasRing);

		badge.Link.Focus(NavigationMethod.Tab);

		Assert.True(badge.HasRing);
	});

	[Fact]
	public Task A_status_too_long_for_the_bar_shows_in_full_in_a_tooltip() => AppWindow.Open(new HubSettings(), window =>
	{
		window.Model.Tell(LongStatus);
		window.Settle();

		Assert.Equal(window.Model.Status, ToolTip.GetTip(window.View.FindControl<Control>("StatusText")!));
	});
}
