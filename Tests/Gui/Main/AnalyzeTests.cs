using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Main;

[Trait("Area", "Gui")]
public sealed class AnalyzeTests : IDisposable
{
	private readonly Hub _hub = new("hash");

	public void Dispose() => _hub.Dispose();

	[Fact]
	public async Task An_analysis_shows_the_character_and_changes_no_file()
	{
		var ini = _hub.AddMod("Vega");
		var files = Directory.GetFiles(_hub.Mods, "*", SearchOption.AllDirectories);
		await _hub.Choose(_hub.Mods);

		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);

		Assert.Equal(ReportPage.Analysis, _hub.Model.Page);
		Assert.Contains("Vega", Assert.Single(Assert.Single(_hub.Model.Analysis!.Mods).Components));
		Assert.Contains(SampleMod.OldHash, File.ReadAllText(ini));
		Assert.Equal(files, Directory.GetFiles(_hub.Mods, "*", SearchOption.AllDirectories));
	}

	[Fact]
	public async Task An_analysis_covers_only_the_ticked_mods()
	{
		_hub.AddMod("Chosen");
		_hub.AddMod("Other");
		await _hub.Choose(_hub.Mods);
		_hub.Untick("Other");

		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);

		Assert.StartsWith("Chosen", Assert.Single(_hub.Model.Analysis!.Mods).Name);
		Assert.Contains("Other", Assert.Single(_hub.Model.Analysis.NotAnalysed));
	}

	[Fact]
	public async Task An_analysis_covers_disabled_mods_only_on_request()
	{
		Hub.Disable(_hub.AddMod("Vega"));
		await _hub.Choose(_hub.Mods);
		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);
		Assert.Empty(_hub.Model.Analysis!.Mods);

		_hub.Model.IncludeDisabled = true;
		await _hub.Model.ResourcesRefresh;
		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);

		Assert.Single(_hub.Model.Analysis.Mods);
	}

	[Fact]
	public async Task An_analysis_of_a_missing_folder_says_what_is_missing()
	{
		var missing = _hub.PathOf("missing");
		await _hub.Choose(missing);

		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);

		Assert.Contains(missing, _hub.Model.Status);
	}

	[Fact]
	public async Task The_quiet_mods_stay_shown_for_the_next_analysis()
	{
		_hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);
		_hub.Model.Analysis!.ShowQuiet = true;

		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);

		Assert.True(_hub.Model.Analysis.ShowQuiet);
	}

	[Fact]
	public async Task The_value_ranges_setting_changes_an_analysis_on_screen()
	{
		SampleMod.Write(Path.Combine(_hub.Mods, "Toggle"), """
			[Constants]
			global persist $menu = 0

			[KeyMenu]
			key = m
			type = cycle
			$menu = 0, 1, 2, 3
			""");
		var settings = new HubSettings { CompactValues = false };
		using var look = new Look(settings);
		var model = _hub.Open(settings, look.Model);
		model.Path = _hub.Mods;
		await model.AnalyzeCommand.ExecuteAsync(null);
		var mod = model.Analysis!.Mods.Single();
		mod.IsExpanded = true;
		Assert.Contains("0, 1, 2, 3", mod.Variables.Single().States);

		look.Model.CompactValues = true;

		Assert.Contains("0-3", mod.Variables.Single().States);
	}
}
