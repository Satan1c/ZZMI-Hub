using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Host;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Main;

[Trait("Area", "Gui")]
public sealed class PresetTests : IDisposable
{
	private readonly Hub _hub = new();

	public void Dispose() => _hub.Dispose();

	[Fact]
	public void A_preset_ticks_its_tools()
	{
		var preset = HubApi.Tools().Presets[^1];

		_hub.Model.Selection.Presets[^1].ApplyCommand.Execute(null);

		Assert.Equal(preset.Tools.Order(), _hub.Model.Selection.SelectedIds.Order());
	}

	[Fact]
	public void The_first_preset_is_ready_at_the_first_start()
	{
		Assert.True(_hub.Model.Selection.HasSelection);
	}

	[Fact]
	public void Ticked_tools_and_their_options_save_as_a_preset()
	{
		Tick("format");
		Option("format.menu").Restore("bottom");
		_hub.Model.NewPresetName = "  My Look! ";

		_hub.Model.SavePresetCommand.Execute(null);
		Option("format.menu").Restore("remove");
		Tick("hash");

		var saved = _hub.Model.Selection.Presets.Single(p => p.IsUser);
		Assert.Equal(("my-look", "My Look!"), (saved.Id, saved.Summary));
		Assert.Equal("", _hub.Model.NewPresetName);

		saved.ApplyCommand.Execute(null);
		Assert.Equal(["format"], _hub.Model.Selection.SelectedIds);
		Assert.Equal("bottom", Option("format.menu").Value);
	}

	[Fact]
	public void Saving_a_preset_waits_for_a_name_and_a_tool()
	{
		Tick("format");
		Assert.False(_hub.Model.SavePresetCommand.CanExecute(null));

		_hub.Model.NewPresetName = "mine";
		Assert.True(_hub.Model.SavePresetCommand.CanExecute(null));

		Tick();
		Assert.False(_hub.Model.SavePresetCommand.CanExecute(null));
	}

	[Fact]
	public void A_built_in_name_is_not_taken_over()
	{
		var name = _hub.Model.Selection.Presets[0].Id;
		_hub.Model.NewPresetName = name;

		_hub.Model.SavePresetCommand.Execute(null);

		Assert.Equal(Wording.Of(MessageCode.NameTaken, name), _hub.Model.Status);
		Assert.DoesNotContain(_hub.Model.Selection.Presets, p => p.IsUser);
	}

	[Fact]
	public void A_presets_folder_that_cannot_be_written_is_reported()
	{
		File.WriteAllText(_hub.PathOf("presets"), "a file where the folder should be");
		_hub.Model.NewPresetName = "mine";

		_hub.Model.SavePresetCommand.Execute(null);

		Assert.Contains("presets", _hub.Model.Status);
	}

	[Fact]
	public void Only_a_users_own_preset_can_be_deleted()
	{
		_hub.Model.NewPresetName = "mine";
		_hub.Model.SavePresetCommand.Execute(null);
		Assert.All(_hub.Model.Selection.Presets.Where(p => !p.IsUser), p => Assert.False(p.DeleteCommand.CanExecute(null)));

		_hub.Model.Selection.Presets.Single(p => p.IsUser).DeleteCommand.Execute(null);

		Assert.DoesNotContain(_hub.Model.Selection.Presets, p => p.IsUser);
		Assert.Empty(Directory.GetFiles(_hub.PathOf("presets")));
	}

	[Fact]
	public void A_preset_that_cannot_be_deleted_is_reported_and_stays()
	{
		_hub.Model.NewPresetName = "mine";
		_hub.Model.SavePresetCommand.Execute(null);
		using var held = FixedFile.Hold(_hub.PathOf("presets", "mine.json"));

		_hub.Model.Selection.Presets.Single(p => p.IsUser).DeleteCommand.Execute(null);

		Assert.StartsWith(Wording.Of(MessageCode.CouldNotDelete, "mine").TrimEnd('.'), _hub.Model.Status);
		Assert.Contains(_hub.Model.Selection.Presets, p => p.IsUser);
	}

	[Theory]
	[InlineData("{ nope")]
	[InlineData("""{ "id": "torn", "chain": null }""")]
	[InlineData("""{ "id": "torn", "chain": [null] }""")]
	[InlineData("""{ "id": "torn", "chain": ["lint"], "defaults": null }""")]
	public void A_damaged_preset_is_named_and_the_others_still_load(string text)
	{
		WritePreset("torn", text);
		WritePreset("mine", """{ "id": "mine", "chain": ["lint"] }""");

		AssertOnlyMineLoads("torn");
	}

	[Fact]
	public void A_preset_that_cannot_be_read_is_named_and_the_others_still_load()
	{
		WritePreset("mine", """{ "id": "mine", "chain": ["lint"] }""");
		using var locked = new LockedFile(WritePreset("torn", """{ "id": "torn", "chain": ["lint"] }"""));

		AssertOnlyMineLoads("torn");
	}

	[Fact]
	public void A_presets_folder_that_cannot_be_listed_is_named_and_the_built_in_presets_still_load()
	{
		WritePreset("mine", """{ "id": "mine", "chain": ["lint"] }""");
		using var folder = new UnlistableFolder(_hub.PathOf("presets"));

		var window = OpenWindow();

		Assert.Contains(_hub.PathOf("presets"), window.Status);
		Assert.NotEmpty(window.Selection.Presets);
		Assert.DoesNotContain(window.Selection.Presets, p => p.IsUser);
	}

	private void AssertOnlyMineLoads(string named)
	{
		var window = OpenWindow();

		Assert.Contains(named, window.Status);
		Assert.Equal(["mine"], window.Selection.Presets.Where(p => p.IsUser).Select(p => p.Id));
	}

	private MainViewModel OpenWindow() =>
		new MainViewModel(_hub.Picker, ApiCatalog.From(ToolCatalog.Load(_hub.PathOf("presets")))).WithoutEditors(_hub.Picker);

	private string WritePreset(string id, string text)
	{
		var file = Path.Combine(Directory.CreateDirectory(_hub.PathOf("presets")).FullName, id + ".json");
		File.WriteAllText(file, text);

		return file;
	}

	private void Tick(params string[] ids)
	{
		foreach (var tool in _hub.Model.Selection.Tools)
			tool.IsSelected = ids.Contains(tool.Id);
	}

	private OptionViewModel Option(string key) => _hub.Model.Selection.Options.Single(o => o.Key == key);
}
