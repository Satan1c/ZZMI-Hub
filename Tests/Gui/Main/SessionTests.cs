using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Main;

[Trait("Area", "Gui")]
public sealed class SessionTests : IDisposable
{
	private readonly Hub _hub = new();

	public void Dispose() => _hub.Dispose();

	[Fact]
	public void The_next_start_continues_where_the_last_one_ended()
	{
		var store = new SettingsStore(_hub.PathOf("settings.json"));
		_hub.Model.Path = _hub.Mods;
		(_hub.Model.DryRun, _hub.Model.Backup, _hub.Model.IncludeDisabled) = (true, false, true);
		foreach (var tool in _hub.Model.Selection.Tools)
			tool.IsSelected = tool.Id == "format";
		_hub.Model.Selection.Options.Single(o => o.Key == "format.menu").Restore("bottom");
		store.Save(_hub.Model.Remember());

		var next = _hub.Open(store.Load());

		Assert.Equal((_hub.Mods, _hub.Data, true, false, true), (next.Path, next.Data.DataPath, next.DryRun, next.Backup, next.IncludeDisabled));
		Assert.Equal(["format"], next.Selection.SelectedIds);
		Assert.Equal("bottom", next.Selection.Options.Single(o => o.Key == "format.menu").Value);
	}

	[Fact]
	public void Turning_off_the_check_at_the_start_is_remembered()
	{
		Assert.True(_hub.Model.AppUpdate.CheckAtStart);

		_hub.Model.AppUpdate.CheckAtStart = false;

		Assert.False(_hub.Open(_hub.Model.Remember()).AppUpdate.CheckAtStart);
	}

	[Fact]
	public void The_places_the_data_comes_from_are_kept()
	{
		var settings = new HubSettings
		{
			AssetRepository = "me/assets", LodRepository = "me/lods", DataSource = DataSource.GitHub, AssetClone = "/assets",
		};

		var data = _hub.Open(settings).Data;

		Assert.Equal(("github:me/assets", "github:me/lods"), (data.GitHub.Label, data.LodsLabel));
		Assert.Equal((DataSource.GitHub, "/assets"), (data.Source, data.AssetClone));
	}

	[Fact]
	public void A_changed_source_of_data_is_remembered()
	{
		_hub.Model.Data.Source = DataSource.LocalClone;
		_hub.Model.Data.AssetClone = "/other";
		_hub.Model.Data.LodClone = "/lods";

		var remembered = _hub.Model.Remember();

		Assert.Equal((DataSource.LocalClone, "/other", "/lods"), (remembered.DataSource, remembered.AssetClone, remembered.LodClone));
	}

	[Fact]
	public void An_emptied_path_is_forgotten()
	{
		_hub.Model.Path = _hub.Mods;
		_hub.Model.Path = "";

		Assert.Null(_hub.Model.Remember().LastPath);
	}

	[Fact]
	public void Refreshing_backups_is_never_remembered()
	{
		_hub.Model.RefreshBackups = true;

		Assert.False(_hub.Open(_hub.Model.Remember()).RefreshBackups);
	}
}
