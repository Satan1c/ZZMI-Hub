using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Localization;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Gui.Localization;

[Trait("Area", "Gui")]
[Collection(LanguageState.Name)]
public sealed class LanguageTests : IDisposable
{
	private const string Id = "uk";
	private const string Foreign = "Немає інструментів";

	private readonly LanguageFolder _languages = new();

	public void Dispose() => _languages.Dispose();

	private static string Shown => Wording.Of(MessageCode.NoTools).TrimEnd('.');

	private static MainViewModel Window(LanguageViewModel language)
	{
		var picker = new FakePicker();

		return new MainViewModel(picker, HubApi.Tools()) { Language = language }.WithoutEditors(picker);
	}

	private static void Choose(LanguageViewModel model, string id) => model.Selected = model.Choices.Single(choice => choice.Id == id);

	private static IEnumerable<string> Listed(LanguageViewModel model) => model.Choices.Select(choice => choice.Id);

	private void Install(string text = Foreign, string? manifest = null) => _languages.Add(Id, $"NoTools,{text}\n", manifest);

	private static async Task Update(LanguageViewModel model)
	{
		await model.Updates.CheckCommand.ExecuteAsync(null);
		await model.Updates.Rows.Single().UpdateCommand.ExecuteAsync(null);
	}

	private HostedRepository Offer(string text)
	{
		var repository = new HostedRepository();
		var manifest = LanguageFolder.Manifest($", \"git\": \"{repository.Url}\"");
		Install("Old", manifest);
		repository.Commit((LanguageManifest.FileName, manifest), (LanguageReader.MessagesFile, $"key,text\nNoTools,{text}\n"));

		return repository;
	}

	[Fact]
	public void A_chosen_language_is_used_and_kept_after_a_restart()
	{
		Install();
		var model = _languages.Open();
		var english = Shown;

		Choose(model, Id);

		Assert.Equal(Foreign, Shown);
		var settings = new HubSettings();
		model.Remember(settings);
		Assert.Equal(Id, _languages.Open(settings.Language).Selected!.Id);
		Choose(model, Language.EnglishId);
		Assert.Equal(english, Shown);
	}

	[Fact]
	public void Each_language_is_listed_with_its_name_author_and_version()
	{
		Install();

		var label = _languages.Open().Choices.Single(choice => choice.Id == Id).Label;

		Assert.All(["Test", "Ann", "1.2.0"], part => Assert.Contains(part, label));
	}

	[Fact]
	public void Texts_a_language_has_wrong_are_listed_with_their_line()
	{
		_languages.Add(Id, $"NoTools,{Foreign}\nNope,x\n");

		var model = _languages.Open(Id);

		Assert.Equal(Foreign, Shown);
		var problem = Assert.Single(model.Problems);
		Assert.Contains("Nope", problem);
		Assert.Contains("3", problem);
	}

	[Fact]
	public void A_language_made_for_an_older_app_warns_in_the_status_line()
	{
		_languages.Add(Id, "Nope,x\n", LanguageFolder.Manifest(", \"app\": \"0.0.1\""));
		var model = _languages.Open(Id);

		Assert.Contains("0.0.1", model.Warning);
		Assert.Equal(model.Warning, Window(model).Status);

		Choose(model, Language.EnglishId);
		Assert.Null(model.Warning);
	}

	[Fact]
	public void A_remembered_language_that_is_gone_gives_way_to_english()
	{
		var model = _languages.Open("gone");
		var window = Window(model);

		model.Start("1.0.0");

		Assert.Equal(Language.EnglishId, model.Selected!.Id);
		Assert.False(window.ShowRestart);
	}

	[Fact]
	public void The_english_texts_are_written_out_to_translate_and_english_is_listed_once()
	{
		Install();
		var model = _languages.Open(Id);

		model.Start("1.0.0");
		model.OpenFolderCommand.Execute(null);

		Assert.True(File.Exists(Path.Combine(_languages.Path, Language.EnglishId, LanguageReader.MessagesFile)));
		Assert.Equal([Language.EnglishId, Id], Listed(model));
		Assert.Equal(Id, model.Selected!.Id);
		Assert.Equal([_languages.Path], _languages.Revealed);
	}

	[Fact]
	public void A_languages_folder_that_cannot_be_written_is_a_problem_and_leaves_english()
	{
		using var folder = new TempFolder();
		var blocked = Path.Combine(folder.Path, "languages");
		File.WriteAllText(blocked, "");
		var model = new LanguageViewModel(new HubSettings(), _ => { }, blocked);

		model.Start("1.0.0");

		Assert.Equal([Language.EnglishId], Listed(model));
		Assert.Contains(blocked, Assert.Single(model.Problems));
	}

	[Fact]
	public void A_languages_folder_that_cannot_be_made_is_told_instead_of_opened()
	{
		using var folder = new TempFolder();
		var blocked = Path.Combine(folder.Path, "languages");
		File.WriteAllText(blocked, "");
		List<string> revealed = [];
		var model = new LanguageViewModel(new HubSettings(), revealed.Add, blocked);

		model.OpenFolderCommand.Execute(null);

		Assert.Contains(blocked, model.Warning);
		Assert.Empty(revealed);
	}

	[Fact]
	public void Another_language_asks_for_a_restart_until_the_first_one_is_back()
	{
		Install();
		var model = _languages.Open();
		var window = Window(model);

		Choose(model, Id);
		Assert.True(window.ShowRestart);

		Choose(model, Language.EnglishId);
		Assert.False(window.ShowRestart);
	}

	[Fact]
	public async Task Updating_the_language_in_use_applies_the_new_texts_and_asks_for_a_restart()
	{
		using var repository = Offer("New");
		var model = _languages.Open(Id);
		var window = Window(model);

		await Update(model);

		Assert.Equal(("New", true), (Shown, window.ShowRestart));
	}

	[Fact]
	public async Task Updating_another_language_asks_for_no_restart()
	{
		using var repository = Offer("New");
		var model = _languages.Open();
		var window = Window(model);

		await Update(model);

		Assert.False(window.ShowRestart);
	}

	[Fact]
	public void A_source_that_is_no_git_address_is_a_problem()
	{
		Install(manifest: LanguageFolder.Manifest(", \"git\": \"https://host/uk\""));

		Assert.Contains("https://host/uk", Assert.Single(_languages.Open(Id).Problems));
	}

	[Fact]
	public void A_language_added_by_hand_shows_once_the_settings_open()
	{
		var model = _languages.Open();
		Install();

		Window(model).ShowSettings = true;

		Assert.Equal([Language.EnglishId, Id], Listed(model));
	}

	[Theory]
	[InlineData("{")]
	[InlineData("""{ "name": "Torn", "author": null }""")]
	public void A_broken_language_is_a_problem_until_it_is_gone(string manifest)
	{
		var model = _languages.Open();
		_languages.Write("torn", LanguageManifest.FileName, manifest);
		model.Rescan();
		Assert.Contains("torn", Assert.Single(model.Problems));

		_languages.Remove("torn");
		model.Rescan();

		Assert.False(model.HasProblems);
	}

	[Theory]
	[InlineData(LanguageManifest.FileName)]
	[InlineData(LanguageReader.MessagesFile)]
	public void A_language_that_cannot_be_read_is_a_problem_and_english_is_shown(string file)
	{
		Install();
		var english = Shown;
		using var locked = new LockedFile(Path.Combine(_languages.Path, Id, file));

		var model = _languages.Open(Id);

		Assert.Equal(english, Shown);
		Assert.Contains(model.Problems, problem => problem.Contains(Id));
	}

	[Fact]
	public void The_language_in_use_stays_when_its_folder_goes()
	{
		Install();
		var model = _languages.Open(Id);

		_languages.Remove(Id);
		model.Rescan();

		var settings = new HubSettings();
		model.Remember(settings);
		Assert.Equal((Id, Foreign), (settings.Language, Shown));
		Assert.Contains(Id, Listed(model));
	}

	[Fact]
	public void A_list_that_drops_its_selection_while_it_is_refilled_changes_no_language()
	{
		Install();
		var model = _languages.Open(Id);
		model.PropertyChanged += (_, change) => model.Selected = change.PropertyName == nameof(model.Choices) ? null : model.Selected;
		_languages.Add("de", "");

		model.Rescan();

		Assert.Equal((Id, Foreign), (model.Selected?.Id, Shown));
	}
}
