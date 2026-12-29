using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Appearance;

[Trait("Area", "Gui")]
public sealed class OverlayTests : IDisposable
{
	private const string Theme = "#111111";
	private const string First = "#222222";
	private const string Second = "#333333";

	private readonly Look _look = new();

	public void Dispose() => _look.Dispose();

	private OverlayViewModel this[string id] => _look.Model.Overlays.Single(overlay => overlay.Id == id);

	private void Install(params string[] ticked)
	{
		_look.Folder.Add("night", ThemeText.Colors(Theme))
			.Add("first", ThemeText.Overlay, ThemeText.Colors(First))
			.Add("second", ThemeText.Overlay, ThemeText.Colors(Second))
			.Write("newer", ThemeText.Manifest("newer", ThemeText.Overlay + ", \"format\": 9"));
		(_look.Settings.Theme, _look.Settings.ThemeOverlays) = ("night", [.. ticked]);

		_look.Open();
	}

	private IEnumerable<string> Listed() => _look.Model.Overlays.Select(overlay => overlay.Id);

	[Fact]
	public void Overlays_are_listed_apart_from_the_themes()
	{
		Install();

		Assert.Equal(["plain", "night"], _look.Model.Themes.Select(theme => theme.Id));
		Assert.Equal(["first", "newer", "second"], Listed());
	}

	[Fact]
	public void Ticking_an_overlay_applies_it_over_the_theme_and_unticking_takes_it_away()
	{
		Install();

		this["first"].IsEnabled = true;
		Assert.Equal((First, "night"), (_look.Act, _look.Model.Current!.Id));

		this["first"].IsEnabled = false;
		Assert.Equal(Theme, _look.Act);
	}

	[Fact]
	public void The_last_overlay_wins_and_can_be_moved()
	{
		Install();
		this["second"].IsEnabled = true;
		this["first"].IsEnabled = true;
		Assert.Equal((First, "second"), (_look.Act, Listed().First()));

		this["first"].MoveUpCommand.Execute(null);
		Assert.Equal((Second, "first"), (_look.Act, Listed().First()));

		this["first"].MoveDownCommand.Execute(null);
		Assert.Equal((First, "second"), (_look.Act, Listed().First()));
	}

	[Fact]
	public void The_first_overlay_cannot_move_up_nor_the_last_one_down()
	{
		Install("first", "second");

		this["first"].MoveUpCommand.Execute(null);
		this["second"].MoveDownCommand.Execute(null);

		Assert.Equal(["first", "second", "newer"], Listed());
	}

	[Fact]
	public void Ticked_overlays_and_their_order_are_kept_after_a_restart()
	{
		Install("second", "first");

		_look.Restart();

		Assert.Equal(["second", "first", "newer"], Listed());
		Assert.Equal((true, true, First), (this["second"].IsEnabled, this["first"].IsEnabled, _look.Act));
	}

	[Fact]
	public void An_overlay_that_is_gone_or_unusable_is_not_applied_but_keeps_its_place()
	{
		Install("second", "gone", "newer", "first");
		Assert.False(this["newer"].IsEnabled);

		_look.Folder.Add("gone", ThemeText.Overlay).Add("newer", ThemeText.Overlay);
		_look.Restart();

		Assert.Equal(["second", "gone", "newer", "first"], Listed());
	}

	[Fact]
	public void An_overlay_for_a_newer_app_says_why_it_cannot_be_used()
	{
		Install();

		Assert.False(this["newer"].IsSupported);
		Assert.Contains("9", this["newer"].Note);
	}

	[Fact]
	public void An_overlay_changes_how_the_window_is_laid_out()
	{
		_look.Folder.Add("night", ("shape.json", """{ "shadow": 4 }""")).Add("flat", ThemeText.Overlay, ("shape.json", """{ "shadow": 0 }"""));
		_look.Settings.Theme = "night";
		Assert.True(_look.Open().Lifts);

		this["flat"].IsEnabled = true;

		Assert.False(_look.Model.Lifts);
	}
}
