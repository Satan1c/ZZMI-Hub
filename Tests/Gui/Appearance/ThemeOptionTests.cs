using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Appearance;

[Trait("Area", "Gui")]
public sealed class ThemeOptionTests : IDisposable
{
	private const string Quiet = "#111111";
	private const string Loud = "#222222";

	private readonly Look _look = new();

	public void Dispose() => _look.Dispose();

	private void Install(string id, string members = "") => _look.Folder.Add(
		id, $"{ThemeText.Options(ThemeText.Option("bold", "bold", byDefault: true), ThemeText.Option("extra", "extra"))}{members}",
		ThemeText.Colors(Quiet), ("bold.json", ThemeText.Act(Loud)), ("extra.json", ThemeText.Act("#333333")));

	private ThemeOptionViewModel Option(string name) => _look.Model.Options.Single(option => option.Name.StartsWith(name, StringComparison.Ordinal));

	private void Use(string id)
	{
		_look.Settings.Theme = id;
		_look.Open();
	}

	[Fact]
	public void Options_start_at_their_default_and_a_switched_one_is_kept_after_a_restart()
	{
		Install("night");
		Use("night");
		Assert.Equal((true, false, Loud), (Option("bold").IsOn, Option("extra").IsOn, _look.Act));

		Option("bold").IsOn = false;
		Assert.Equal(Quiet, _look.Act);

		_look.Restart();
		Assert.Equal((false, Quiet), (Option("bold").IsOn, _look.Act));
	}

	[Fact]
	public void The_options_of_a_base_theme_are_offered_with_its_name()
	{
		Install("night");
		_look.Folder.Add("late", ThemeText.Extends("night"));
		Use("late");
		Assert.Contains("The night", Option("bold").Name);

		Option("bold").IsOn = false;

		Assert.Equal(Quiet, _look.Act);
		Use("night");
		Assert.True(Option("bold").IsOn);
	}

	[Fact]
	public void An_option_shows_its_name_and_description_and_its_id_without_a_name()
	{
		_look.Folder.Add("night", ThemeText.Options("""{ "id": "a", "name": "Bold", "description": "Louder" }""", """{ "id": "b" }"""));
		Use("night");

		Assert.Equal([("Bold", "Louder"), ("b", null)], _look.Model.Options.Select(option => (option.Name, option.Description)));
	}

	[Fact]
	public void An_overlay_has_options_of_its_own()
	{
		Install("soft", ", " + ThemeText.Overlay);
		_look.Settings.ThemeOverlays = ["soft"];
		_look.Open();
		var bold = _look.Model.Overlays.Single().Options[0];
		Assert.Equal(Loud, _look.Act);

		bold.IsOn = false;

		Assert.Equal(Quiet, _look.Act);
		Assert.False(_look.Restart().Overlays.Single().Options[0].IsOn);
	}
}
