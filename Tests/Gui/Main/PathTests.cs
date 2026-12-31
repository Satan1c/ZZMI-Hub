using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Main;

[Trait("Area", "Gui")]
public sealed class PathTests : IDisposable
{
	private readonly Hub _hub = new("hash");

	public void Dispose() => _hub.Dispose();

	[Fact]
	public async Task Browsing_sets_the_path_and_cancelling_keeps_it()
	{
		_hub.Picker.Folders.Enqueue(_hub.Mods);

		await _hub.Model.BrowseCommand.ExecuteAsync(null);
		await _hub.Model.BrowseCommand.ExecuteAsync(null);

		Assert.Equal(_hub.Mods, _hub.Model.Path);
	}

	[Fact]
	public async Task A_chosen_folder_lists_its_mods_and_their_buffers()
	{
		_hub.AddMod("Characters", "Vega");
		_hub.AddMod("Characters", "Nova");
		_hub.AddMod("Loose");

		await _hub.Choose(_hub.Mods);

		Assert.Equal(["Characters", "Loose"], _hub.Model.Mods.Roots.Select(r => r.Name));
		Assert.Equal(["Nova", "Vega"], _hub.Model.Mods.Roots[0].Children.Select(c => c.Name));
		Assert.Equal(3, _hub.Model.Selection.Resources.Count(r => r.Name == "ResourceVegaBodyBlend"));
	}

	[Fact]
	public async Task A_single_ini_can_be_chosen_as_well()
	{
		var ini = _hub.AddMod("Vega");
		await _hub.Choose(ini);

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Contains(SampleMod.CurrentHash, File.ReadAllText(ini));
	}

	[Fact]
	public async Task The_newest_path_wins_over_a_scan_still_going()
	{
		_hub.AddMod("Vega");
		_hub.Model.Path = _hub.Mods;
		var older = _hub.Model.ResourcesRefresh;

		await _hub.Choose(_hub.PathOf("missing"));
		await older;

		Assert.False(_hub.Model.Mods.HasMods);
		Assert.Empty(_hub.Model.Selection.Resources);
	}

	[Fact]
	public async Task A_mod_that_cannot_be_read_is_named_when_the_folder_is_chosen()
	{
		using (new LockedFile(_hub.AddMod("Vega")))
			await _hub.Choose(_hub.Mods);

		Assert.Contains(SampleMod.FileName, _hub.Model.Status);
	}

	[Fact]
	public async Task The_status_tells_what_was_found_at_the_path()
	{
		_hub.AddMod("Vega");
		_hub.AddMod("Nova");

		await _hub.Choose(_hub.Mods);
		Assert.Equal(Wording.Of(MessageCode.IniFilesFound, "2", _hub.Mods), _hub.Model.Status);

		await _hub.Choose(_hub.PathOf("missing"));
		Assert.Equal(Wording.Of(MessageCode.PathMissing, _hub.PathOf("missing")), _hub.Model.Status);

		await _hub.Choose("");
		Assert.Equal(Wording.Of(MessageCode.ChoosePath), _hub.Model.Status);
	}

	[Fact]
	public async Task A_late_scan_does_not_replace_the_status_of_an_analysis()
	{
		var ini = _hub.AddMod("Vega");
		var model = new MainViewModel(_hub.Picker, HubApi.Tools(), new HubSettings { DataPath = _hub.Data })
		{
			PathSettleDelay = TimeSpan.FromMilliseconds(300),
		};
		using var locked = new LockedFile(ini);
		model.Path = _hub.Mods;

		await model.AnalyzeCommand.ExecuteAsync(null);
		var summary = model.Status;
		await model.ResourcesRefresh;

		Assert.Equal(summary, model.Status);
	}

	[Fact]
	public void A_pinned_problem_outlives_later_status_lines()
	{
		_hub.Model.Pin(Message.Of(MessageCode.CouldNotRead, "settings.json"));

		_hub.Model.Tell(Message.Of(MessageCode.CouldNotRead, "mod.ini"));

		Assert.Contains("settings.json", _hub.Model.Notice);
		Assert.Contains("mod.ini", _hub.Model.Status);
	}

	[Fact]
	public async Task Presets_that_could_not_load_are_named_at_the_start()
	{
		_hub.AddMod("Vega");
		var catalog = HubApi.Tools() with { Problems = ApiMessage.From([Message.Of(MessageCode.NotValid, "a.json")]) };

		var model = new MainViewModel(_hub.Picker, catalog, new HubSettings { LastPath = _hub.Mods });
		await model.ResourcesRefresh;

		Assert.True(model.Mods.HasMods);
		Assert.Equal(Wording.Of(MessageCode.NotValid, "a.json"), model.Status);
	}
}
