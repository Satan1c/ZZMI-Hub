using System.Text.Json;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class LanguageTests : IDisposable
{
	private readonly TempFolder _home = new();
	private readonly OutdatedMods _mods = new("mod.ini");

	public void Dispose()
	{
		_mods.Dispose();
		_home.Dispose();
	}

	[Fact]
	public void Output_is_in_the_language_chosen_in_the_app()
	{
		Choose("uk", "key,text\nPathMissing,немає {0}\n");

		var run = LookForNothing();

		Assert.Contains("немає", run.Output, StringComparison.OrdinalIgnoreCase);
		Assert.Empty(run.Errors);
	}

	[Fact]
	public void A_text_that_a_language_lacks_shows_in_english()
	{
		var english = LookForNothing().Output;
		Choose("uk", "key,text\nPathMissing,\n");

		var run = LookForNothing();

		Assert.Equal(english, run.Output);
		Assert.Empty(run.Errors);
	}

	[Theory]
	[InlineData("PathMissing,немає {5}")]
	[InlineData("PathMissing,немає {0")]
	[InlineData("PathMissing,немає {0:файлу|файлів}")]
	[InlineData("RunWritten,{0:файл|файли|файлів}")]
	[InlineData("PathMisssing,немає {0}")]
	[InlineData("PathMissing")]
	[InlineData("PathMissing,\"немає {0}")]
	public void A_line_that_does_not_fit_shows_in_english_and_is_named(string line)
	{
		var english = LookForNothing().Output;
		Choose("uk", $"key,text\n{line}\n");

		var run = LookForNothing();

		Assert.Equal(english, run.Output);
		Assert.Contains("messages.csv line 2", run.Errors);
	}

	[Fact]
	public void A_language_that_is_gone_is_reported_and_english_shows()
	{
		var english = LookForNothing().Output;
		File.WriteAllText(Path.Combine(_home.Path, "settings.json"), """{ "language": "uk" }""");

		var run = LookForNothing();

		Assert.Equal(english, run.Output);
		Assert.Contains("uk", run.Errors);
	}

	[Theory]
	[InlineData("manifest.json")]
	[InlineData("messages.csv")]
	public void A_language_that_cannot_be_read_is_reported_and_english_shows(string file)
	{
		Choose("uk", "key,text\nPathMissing,немає {0}\n");

		RunOutcome run;
		using (new LockedFile(Path.Combine(_home.Path, "languages", "uk", file)))
			run = Hub("hash", _mods.Folder, "--data", _mods.Data);

		Assert.Equal(0, run.ExitCode);
		Assert.Contains("uk", run.Errors);
		Assert.True(_mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Warnings_about_a_language_stay_out_of_json()
	{
		Choose("uk", "key,text\nNoSuchText,x\n");

		var run = Hub("hash", _mods.Folder, "--data", _mods.Data, "--json");

		Assert.NotEmpty(run.Errors);
		using var report = JsonDocument.Parse(run.Output);
	}

	[Fact]
	public void Damaged_settings_are_ignored_and_left_as_they_are()
	{
		var settings = Path.Combine(_home.Path, "settings.json");
		File.WriteAllText(settings, "{ \"language\": ");

		var run = Hub("hash", _mods.Folder, "--data", _mods.Data);

		Assert.Equal(0, run.ExitCode);
		Assert.Equal([settings], Directory.EnumerateFiles(_home.Path, "settings*"));
	}

	[Fact]
	public void Settings_that_cannot_be_read_stop_the_command()
	{
		var settings = Path.Combine(_home.Path, "settings.json");
		File.WriteAllText(settings, "{}");

		RunOutcome run;
		using (new FileStream(settings, FileMode.Open, FileAccess.Read, FileShare.None))
			run = Hub("hash", _mods.Folder, "--data", _mods.Data);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(settings, run.Output);
		Assert.False(_mods.IsUpdated("mod.ini"));
	}

	private void Choose(string id, string messages)
	{
		var folder = Directory.CreateDirectory(Path.Combine(_home.Path, "languages", id)).FullName;
		File.WriteAllText(Path.Combine(folder, "manifest.json"), """{ "name": "Українська" }""");
		File.WriteAllText(Path.Combine(folder, "messages.csv"), messages);
		File.WriteAllText(Path.Combine(_home.Path, "settings.json"), $$"""{ "language": "{{id}}" }""");
	}

	private RunOutcome LookForNothing() => Hub("hash", _mods.PathOf("missing"), "--data", _mods.Data);

	private RunOutcome Hub(params string[] arguments) => new HubProcess { Home = _home.Path }.Run(arguments);
}
