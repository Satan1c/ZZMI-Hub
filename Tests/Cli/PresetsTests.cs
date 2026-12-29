using System.Text.Json;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class PresetsTests : IDisposable
{
	private readonly TempFolder _home = new();

	public void Dispose() => _home.Dispose();

	[Fact]
	public void The_shipped_preset_is_listed_with_its_tools()
	{
		var run = Hub("presets");

		Assert.Equal(0, run.ExitCode);
		Assert.Matches("fix = format .* split .* texcoord .* blend .* hash", run.Output);
	}

	[Fact]
	public void A_saved_preset_runs_as_a_command_with_its_settings()
	{
		using var mods = new OutdatedMods("mod.ini");

		var saved = Hub("presets", "save", "preview", "format,hash", "--set", "dry-run, mode=convert");
		var run = Hub("preview", mods.Folder, "--data", mods.Data);

		Assert.Equal(0, saved.ExitCode);
		Assert.Equal(0, run.ExitCode);
		Assert.Contains(OutdatedMods.NewHash, run.Output);
	}

	[Fact]
	public void A_setting_of_a_preset_can_be_changed_for_one_run()
	{
		using var mods = new OutdatedMods("mod.ini");
		Hub("presets", "save", "mine", "texcoord,hash", "--set", "mode=sideways");

		var asSaved = Hub("mine", mods.Folder, "--data", mods.Data);
		var changed = Hub("mine", mods.Folder, "--data", mods.Data, "--mode", "convert");

		Assert.Equal(1, asSaved.ExitCode);
		Assert.Equal(0, changed.ExitCode);
	}

	[Fact]
	public void A_setting_of_a_preset_may_have_an_equals_sign()
	{
		Hub("presets", "save", "mine", "blend", "--set", "map=12=4");

		Assert.Contains("12=4", Hub("presets").Output);
	}

	[Theory]
	[InlineData("mode=convert, mode=declare")]
	[InlineData("mode=convert, MODE=convert")]
	public void A_setting_given_twice_is_named_and_nothing_is_saved(string settings)
	{
		var run = Hub("presets", "save", "mine", "texcoord", "--set", settings);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("'mode'", run.Output);
		Assert.Empty(run.Errors);
		Assert.Empty(Directory.EnumerateFiles(_home.Path, "*", SearchOption.AllDirectories));
	}

	[Fact]
	public void A_preset_can_be_built_on_another()
	{
		Hub("presets", "save", "mine", "fix,slotfix");

		Assert.Matches("mine.* = format .* split .* texcoord .* blend .* hash .* slotfix", Hub("presets").Output);
	}

	[Fact]
	public void A_preset_may_be_built_on_one_that_comes_after_it()
	{
		Hub("presets", "save", "zulu", "hash");
		Hub("presets", "save", "mike", "zulu");
		Hub("presets", "save", "alpha", "mike");

		Assert.Matches("alpha.* = hash", Hub("presets").Output);
	}

	[Fact]
	public void The_list_marks_the_presets_of_the_user()
	{
		Hub("presets", "save", "mine", "hash");

		var list = Hub("presets").Output;

		Assert.Matches("(?m)^fix = ", list);
		Assert.Matches("(?m)^mine .+ = hash", list);
	}

	[Fact]
	public void A_saved_preset_shows_the_summary_it_was_given()
	{
		Hub("presets", "save", "mine", "hash", "--summary", "Only the hashes");

		Assert.Contains("Only the hashes", Hub("--help").Output);
	}

	[Fact]
	public void A_preset_in_a_list_brings_its_settings_along()
	{
		using var mods = new OutdatedMods("mod.ini");
		Hub("presets", "save", "mine", "texcoord", "--set", "mode=sideways");

		Assert.Equal(1, Hub("run", "hash,mine", mods.Folder, "--data", mods.Data).ExitCode);
	}

	[Fact]
	public void Saving_again_replaces_a_preset()
	{
		Hub("presets", "save", "mine", "hash");
		var again = Hub("presets", "save", "mine", "split");

		var listed = Hub("presets").Output;

		Assert.Equal(0, again.ExitCode);
		Assert.Matches("mine.* = split", listed);
		Assert.DoesNotMatch("mine.* = hash", listed);
	}

	[Fact]
	public void A_deleted_preset_is_no_command_any_more()
	{
		Hub("presets", "save", "mine", "hash");

		var deleted = Hub("presets", "delete", "mine");

		Assert.Equal(0, deleted.ExitCode);
		Assert.Equal(1, Hub("mine", "--help").ExitCode);
	}

	[Theory]
	[InlineData("Mine")]
	[InlineData("../mine")]
	[InlineData("my preset")]
	[InlineData("hash")]
	[InlineData("fix")]
	[InlineData("restore")]
	[InlineData("nul")]
	[InlineData("com1")]
	public void A_name_that_cannot_be_a_command_is_refused(string name)
	{
		var run = Hub("presets", "save", name, "hash");

		Assert.Equal(1, run.ExitCode);
		Assert.Empty(Directory.EnumerateFiles(_home.Path, "*", SearchOption.AllDirectories));
	}

	[Theory]
	[InlineData("save", "mine", "hsah")]
	[InlineData("save", "mine", "mine")]
	[InlineData("save", "mine")]
	[InlineData("delete", "mine")]
	[InlineData("delete", "../presets/mine")]
	[InlineData("remove", "mine")]
	public void A_request_that_cannot_be_met_fails(params string[] arguments) => Assert.Equal(1, Hub(["presets", .. arguments]).ExitCode);

	[Fact]
	public void The_app_folder_is_not_made_for_a_preset()
	{
		var home = Path.Combine(_home.Path, "not-made-yet");

		var run = new HubProcess { Home = home }.Run("presets", "save", "mine", "hash");

		Assert.Equal(1, run.ExitCode);
		Assert.False(Directory.Exists(home));
	}

	[Theory]
	[InlineData("{ \"id\": ")]
	[InlineData("{}")]
	[InlineData("""{ "id": "broken", "chain": ["no-such-tool"] }""")]
	[InlineData("""{ "id": "broken", "chain": ["broken"] }""")]
	[InlineData("""{ "id": "hash", "chain": ["split"] }""")]
	[InlineData("""{ "id": "restore", "chain": ["split"] }""")]
	public void A_preset_file_that_cannot_be_used_is_named_and_the_others_work(string text)
	{
		Hub("presets", "save", "mine", "hash");
		File.WriteAllText(Path.Combine(_home.Path, "presets", "broken.json"), text);

		var listed = Hub("presets");

		Assert.Equal(0, listed.ExitCode);
		Assert.Matches("broken|'hash'|'restore'", listed.Output);
		Assert.Contains("mine", listed.Output);
		Assert.Equal(0, Hub("mine", "--help").ExitCode);
	}

	[Fact]
	public void A_preset_that_cannot_be_used_is_reported_and_other_commands_work()
	{
		using var mods = new OutdatedMods("mod.ini");
		Hub("presets", "save", "mine", "hash");

		RunOutcome run, gone;
		using (new LockedFile(Path.Combine(_home.Path, "presets", "mine.json")))
		{
			run = Hub("hash", mods.Folder, "--data", mods.Data, "--json");
			gone = Hub("mine", mods.Folder, "--data", mods.Data);
		}

		Assert.Equal(0, run.ExitCode);
		Assert.Contains("mine.json", run.Errors);
		Assert.True(mods.IsUpdated("mod.ini"));
		using var report = JsonDocument.Parse(run.Output);

		Assert.Equal(1, gone.ExitCode);
		Assert.Contains("mine.json", gone.Errors);
	}

	[Fact]
	public void A_presets_folder_that_cannot_be_read_is_reported_and_other_commands_work()
	{
		using var mods = new OutdatedMods("mod.ini");
		var folder = Directory.CreateDirectory(Path.Combine(_home.Path, "presets")).FullName;

		using var closed = new UnlistableFolder(folder);

		var run = Hub("hash", mods.Folder, "--data", mods.Data);

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(folder, run.Errors);
		Assert.True(mods.IsUpdated("mod.ini"));
	}

	private RunOutcome Hub(params string[] arguments) => new HubProcess { Home = _home.Path }.Run(arguments);
}
