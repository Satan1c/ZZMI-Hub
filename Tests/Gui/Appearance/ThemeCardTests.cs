using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Themes.Support;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Tests.Gui.Appearance;

[Trait("Area", "Gui")]
public sealed class ThemeCardTests : IDisposable
{
	private const string Day = "day";
	private const string Night = "night";

	private readonly Look _look = new();

	public void Dispose() => _look.Dispose();

	private void Choose(string id) => Card(id).ChooseCommand.Execute(null);

	private ThemeCardViewModel Card(string id) => _look.Model.Themes.Single(theme => theme.Id == id);

	[Fact]
	public void A_card_shows_the_name_author_and_colours_of_its_theme()
	{
		(string, string) colors = ("colors.json", """{ "ground": "#101010", "surface": "#202020", "act": "#303030", "select": "#404040" }""");
		_look.Folder.Add(Night, "\"author\": \"Ann\", \"version\": \"2.0.1\"", colors);
		_look.Open();

		var card = Card(Night);

		Assert.Equal("The night", card.Name);
		Assert.Contains("Ann", card.Note);
		Assert.Contains("2.0.1", card.Note);
		Assert.Equal(["#101010", "#202020", "#303030", "#404040"], [card.Ground, card.Surface, card.Act, card.Select]);
	}

	[Fact]
	public void Choosing_a_card_applies_the_theme_and_keeps_it_after_a_restart()
	{
		_look.Folder.Add(Day, ThemeText.Colors("#111111")).Add(Night, ThemeText.Colors("#222222"));
		_look.Open();
		Choose(Day);

		Choose(Night);

		Assert.Equal("#222222", _look.Act);
		Assert.Equal([Night], _look.Model.Themes.Where(theme => theme.IsSelected).Select(theme => theme.Id));
		Assert.Equal(Night, _look.Restart().Current!.Id);
	}

	[Fact]
	public void A_theme_for_a_newer_app_is_listed_with_the_reason_and_cannot_be_chosen()
	{
		_look.Folder.Write(Night, ThemeText.Manifest(Night, "\"format\": 9"));
		_look.Settings.Theme = Night;

		_look.Open();

		Assert.False(Card(Night).ChooseCommand.CanExecute(null));
		Assert.Contains(Card(Night).Theme.Unsupported!.Sentence().TrimEnd('.'), Card(Night).Note, StringComparison.OrdinalIgnoreCase);
		Assert.Equal(ThemeManifest.PlainId, _look.Model.Current!.Id);
	}

	[Fact]
	public void A_remembered_theme_that_is_gone_gives_way_to_the_plain_one()
	{
		_look.Settings.Theme = "gone";

		_look.Open();

		Assert.Equal(ThemeManifest.PlainId, _look.Model.Current!.Id);
		Assert.Equal(Theme.Plain.Text("colors.act"), _look.Act);
	}

	[Fact]
	public void A_broken_theme_is_named_and_the_others_still_load()
	{
		_look.Folder.Add(Day).Write("torn", (ThemeManifest.FileName, "{"));

		_look.Open();

		Assert.Contains("torn", _look.Model.Message);
		Assert.Contains(_look.Model.Themes, theme => theme.Id == Day);
	}

	[Theory]
	[InlineData("\"id\": null")]
	[InlineData("\"fonts\": null")]
	[InlineData("\"fonts\": [null]")]
	[InlineData("\"modules\": null")]
	[InlineData("\"modules\": { \"colors\": null }")]
	[InlineData("\"atlases\": null")]
	[InlineData("\"atlases\": { \"mine\": null }")]
	[InlineData("\"options\": null")]
	[InlineData("\"options\": [null]")]
	[InlineData("\"options\": [{ \"id\": \"dots\", \"modules\": { \"colors\": null } }]")]
	public void A_theme_with_a_null_is_named_and_the_others_still_load(string member)
	{
		_look.Folder.Add(Day).Write("torn", (ThemeManifest.FileName, $$"""{ "format": 1, "id": "torn", {{member}} }"""));

		_look.Open();

		Assert.Contains("torn", _look.Model.Message);
		Assert.Equal([ThemeManifest.PlainId, Day], _look.Model.Themes.Select(theme => theme.Id));
	}

	[Fact]
	public void A_theme_whose_manifest_cannot_be_read_is_named_and_the_others_still_load()
	{
		_look.Folder.Add(Day).Add("torn");
		using var locked = new LockedFile(_look.Folder.PathOf("torn", ThemeManifest.FileName));

		_look.Open();

		Assert.Contains("torn", _look.Model.Message);
		Assert.Equal([ThemeManifest.PlainId, Day], _look.Model.Themes.Select(theme => theme.Id));
	}

	[Theory]
	[InlineData("colors.json")]
	[InlineData("mine.atlas.json")]
	public void A_theme_file_that_cannot_be_read_is_named_and_the_rest_of_the_theme_is_used(string file)
	{
		_look.Folder.Add(
			Night, "\"atlases\": { \"mine\": \"mine.atlas.json\" }",
			ThemeText.Colors("#111111"), ("shape.json", """{ "radius": 3 }"""), ("mine.atlas.json", """{ "image": "a.png" }"""), ("a.png", "png"));
		_look.Settings.Theme = Night;
		using var locked = new LockedFile(_look.Folder.PathOf(Night, file));

		_look.Open();

		Assert.Contains(file, Assert.Single(_look.Model.Problems));
		Assert.Equal((Night, 3), (_look.Model.Current!.Id, _look.Model.Applied.Number("shape.radius")));
	}

	[Fact]
	public void The_problems_of_a_theme_show_on_its_card_and_once_it_is_used()
	{
		_look.Folder.Add(Night, "\"fonts\": [\"gone.ttf\", \"lost.ttf\"]");
		_look.Open();
		Assert.False(_look.Model.HasProblems);
		Assert.Contains("2", Card(Night).Note);

		Choose(Night);

		Assert.Equal(2, _look.Model.Problems.Count);
		Assert.Contains("gone.ttf", _look.Model.Problems[0]);
	}

	[Fact]
	public void The_comfort_settings_are_kept_after_a_restart()
	{
		Assert.Equal((false, true), (_look.Model.ReduceMotion, _look.Model.CompactValues));

		(_look.Model.ReduceMotion, _look.Model.CompactValues) = (true, false);
		_look.Restart();

		Assert.Equal((true, false), (_look.Model.ReduceMotion, _look.Model.CompactValues));
	}

	[Fact]
	public void The_themes_and_app_folders_open_even_before_they_exist()
	{
		_look.Model.OpenFolderCommand.Execute(null);
		_look.Model.OpenAppFolderCommand.Execute(null);

		Assert.Equal([_look.Themes, _look.AppFolder], _look.Host.Revealed);
		Assert.True(Directory.Exists(_look.AppFolder));
	}
}
