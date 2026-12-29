using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Settings.Languages;

[Trait("Area", "Settings")]
public sealed class LanguageFolderTests : IDisposable
{
	private readonly TempFolder _languages = new();

	public void Dispose() => _languages.Dispose();

	[Fact]
	public void Each_folder_with_a_manifest_is_a_language_but_not_the_copy_of_english_or_leftovers_of_an_update()
	{
		Install("uk", "Українська");
		Install("en", "English");
		Install(".uk.replaced", "Українська");
		Install(".uk.update-1", "Українська");

		var (languages, problems) = Text.Languages.List(_languages.Path);

		Assert.Equal("Українська", Assert.Single(languages).Manifest.Name);
		Assert.Empty(problems);
	}

	[Fact]
	public void A_folder_that_is_no_language_is_reported_and_the_others_are_listed()
	{
		Install("uk", "Українська");
		File.WriteAllText(Path.Combine(Folder("broken"), "manifest.json"), "{ nope");
		Folder("empty");

		var (languages, problems) = Text.Languages.List(_languages.Path);

		Assert.Equal(["uk"], languages.Select(language => language.Id));
		Assert.Equal(2, problems.Count);
	}

	[Fact]
	public void A_text_may_hold_commas_quotes_and_lines()
	{
		Install("uk", "Українська", "NoTools,\"так, \"\"ні\"\"\nабо\",note\n");

		Assert.Equal("так, \"ні\"\nабо", Text.Languages.Load(_languages.Path, "uk").Format(Message.Of(MessageCode.NoTools)));
	}

	[Fact]
	public void The_first_of_two_lines_for_a_text_counts()
	{
		Install("uk", "Українська", "NoTools,перший\nNoTools,другий\n");

		var language = Text.Languages.Load(_languages.Path, "uk");

		Assert.Equal("перший", language.Format(Message.Of(MessageCode.NoTools)));
		Assert.Single(language.Problems);
	}

	[Fact]
	public void A_file_without_the_heading_line_is_not_read()
	{
		Install("uk", "Українська");
		File.WriteAllText(Path.Combine(_languages.Path, "uk", "messages.csv"), "NoTools,немає\n");

		var language = Text.Languages.Load(_languages.Path, "uk");

		Assert.Equal(Language.English.Format(Message.Of(MessageCode.NoTools)), language.Format(Message.Of(MessageCode.NoTools)));
		Assert.NotNull(language.Warning);
	}

	private void Install(string id, string name, string rows = "")
	{
		File.WriteAllText(Path.Combine(Folder(id), "manifest.json"), $$"""{ "name": "{{name}}", "app": "1.0.0" }""");
		File.WriteAllText(Path.Combine(Folder(id), "messages.csv"), "key,text,note\n" + rows);
	}

	private string Folder(string id) => Directory.CreateDirectory(Path.Combine(_languages.Path, id)).FullName;
}
