using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Main;

[Trait("Area", "Gui")]
public sealed class SettingsTests : IDisposable
{
	private readonly Hub _hub = new();
	private readonly Look _look = new();

	public void Dispose()
	{
		_look.Dispose();
		_hub.Dispose();
	}

	[Fact]
	public void Opening_the_settings_picks_up_what_was_added_by_hand()
	{
		var data = _hub.PathOf("added.json");
		var model = _hub.Open(new HubSettings { DataPath = data }, _look.Model);
		Assert.False(model.Data.IsAvailable);
		_look.Folder.Add("night");
		File.Copy(_hub.Data, data);

		model.ToggleSettingsCommand.Execute(null);

		Assert.True(model.ShowSettings);
		Assert.Contains(_look.Model.Themes, theme => theme.Id == "night");
		Assert.True(model.Data.IsAvailable);
	}
}
