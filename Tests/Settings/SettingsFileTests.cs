using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings;

[Trait("Area", "Settings")]
public sealed class SettingsFileTests : IDisposable
{
	private const string EverySetting = """
		{
			"schema": 1,
			"lastPath": "/mods",
			"dataPath": "/data/fixer-data.bin",
			"tools": ["hash", "slotfix"],
			"options": { "format": "never" },
			"dryRun": true,
			"backup": false,
			"includeDisabled": true,
			"assetRepository": "me/assets",
			"lodRepository": "me/lods",
			"lodClone": "/clones/lods",
			"assetClone": "/clones/assets",
			"window": { "width": 900, "height": 700, "panelWidth": 300, "maximized": true },
			"theme": "street",
			"themeOverlays": ["neon", "rain"],
			"themeOptions": { "neon": ["bright"] },
			"language": "uk",
			"reduceMotion": true,
			"compactValues": false,
			"gitHubToken": "token",
			"editorFolders": { "zed": "/editors/zed" },
			"appRepository": "me/hub",
			"dataSource": "LocalClone",
			"checkForUpdates": false
		}
		""";

	private readonly TempFolder _folder = new();
	private readonly SettingsStore _store;

	public SettingsFileTests() => _store = new SettingsStore(Path.Combine(_folder.Path, "settings.json"));

	public void Dispose() => _folder.Dispose();

	[Fact]
	public void Every_setting_survives_loading_and_saving()
	{
		File.WriteAllText(_store.Path, EverySetting);

		_store.Save(_store.Load());

		Assert.True(JsonNode.DeepEquals(JsonNode.Parse(EverySetting), JsonNode.Parse(File.ReadAllText(_store.Path))));
	}

	[Fact]
	public void Without_a_file_backups_are_on_and_the_data_comes_from_the_release()
	{
		var settings = _store.Load();

		Assert.Equal((true, false, false, DataSource.Release),
			(settings.Backup, settings.DryRun, settings.IncludeDisabled, settings.DataSource));
		Assert.Empty(Directory.EnumerateFileSystemEntries(_folder.Path));
	}

	[Fact]
	public void A_setting_that_an_older_file_lacks_has_its_default()
	{
		File.WriteAllText(_store.Path, """{ "lastPath": "/mods", "window": { "width": 900 } }""");

		var settings = _store.Load();

		var fresh = new HubSettings();
		Assert.Equal(("/mods", 900), (settings.LastPath, settings.Window.Width));
		Assert.Equal((fresh.Backup, fresh.CompactValues, fresh.AppRepository, fresh.Window.Height),
			(settings.Backup, settings.CompactValues, settings.AppRepository, settings.Window.Height));
		Assert.Empty(settings.ThemeOverlays);
	}

	[Fact]
	public void A_setting_that_only_a_newer_version_knows_does_not_disturb_the_others()
	{
		File.WriteAllText(_store.Path, """{ "schema": 9, "future": { "a": [1] }, "lastPath": "/mods" }""");

		Assert.Equal("/mods", _store.Load().LastPath);
	}

	[Theory]
	[InlineData("\"Something\"")]
	[InlineData("7")]
	[InlineData("{ \"a\": [1] }")]
	[InlineData("null")]
	public void An_unknown_data_source_reads_as_the_release_and_the_rest_stays(string source)
	{
		File.WriteAllText(_store.Path, $$"""{ "lastPath": "/mods", "dataSource": {{source}}, "backup": false }""");

		var settings = _store.Load();

		Assert.Equal((DataSource.Release, "/mods", false), (settings.DataSource, settings.LastPath, settings.Backup));
	}

	[Theory]
	[InlineData("{ not json")]
	[InlineData("")]
	[InlineData("""{ "backup": "maybe" }""")]
	public void A_damaged_file_is_put_aside_and_the_defaults_apply(string damaged)
	{
		File.WriteAllText(_store.Path, damaged);

		var settings = _store.Load();

		Assert.True(settings.Backup);
		Assert.False(File.Exists(_store.Path));
		Assert.Equal(damaged, File.ReadAllText(_store.Path + ".bad"));
	}

	[Fact]
	public void A_file_that_another_program_holds_is_an_error_and_stays_in_place()
	{
		File.WriteAllText(_store.Path, """{ "lastPath": "/mods" }""");

		using (new FileStream(_store.Path, FileMode.Open, FileAccess.Read, FileShare.None))
			Assert.ThrowsAny<IOException>(_store.Load);

		Assert.Equal("/mods", _store.Load().LastPath);
	}

	[Fact]
	public void A_file_that_another_program_holds_only_for_a_moment_is_read()
	{
		File.WriteAllText(_store.Path, """{ "lastPath": "/mods" }""");
		var held = new FileStream(_store.Path, FileMode.Open, FileAccess.Read, FileShare.None);

		var release = new Thread(() =>
		{
			Thread.Sleep(20);
			held.Dispose();
		});
		release.Start();
		var settings = _store.Load();
		release.Join();

		Assert.Equal("/mods", settings.LastPath);
	}

	[Fact]
	public void Saving_makes_the_missing_folder_and_leaves_only_the_file()
	{
		var store = new SettingsStore(Path.Combine(_folder.Path, "new", "hub", "settings.json"));

		store.Save(new HubSettings { LastPath = "/mods" });

		Assert.Equal("/mods", store.Load().LastPath);
		Assert.Equal([store.Path], Directory.EnumerateFiles(_folder.Path, "*", SearchOption.AllDirectories));
	}

	[Fact]
	public void Settings_that_are_a_link_stay_a_link()
	{
		var target = Path.Combine(_folder.Path, "shared.json");
		File.WriteAllText(target, "{}");
		Link.ToFile(_store.Path, target);

		_store.Save(new HubSettings { LastPath = "/mods" });

		Assert.Equal(target, new FileInfo(_store.Path).LinkTarget);
		Assert.Contains("/mods", File.ReadAllText(target));
	}
}
