using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Gui.ViewModels.Data;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Data;

[Trait("Area", "Gui")]
public sealed class DataFileTests : IDisposable
{
	private readonly DataPanel _panel = new();

	public void Dispose() => _panel.Dispose();

	[Fact]
	public async Task A_picked_file_is_described()
	{
		_panel.Picker.Files.Enqueue(_panel.WriteData("mine.bin"));

		await Data.ChooseCommand.ExecuteAsync(null);

		Assert.Equal((true, "1"), (Data.IsAvailable, _panel.Row("Characters")));
	}

	[Fact]
	public void The_description_names_each_source_with_its_commit()
	{
		var file = _panel.PathOf("mine.bin");
		new FixerDatabase { Source = "github:assets@abc1234; lods github:lods@def5678", Characters = [] }.Save(file);

		Data.Use(file);

		Assert.Equal(("github:assets @ abc1234", "github:lods @ def5678"), (_panel.Row("Assets"), _panel.Row("LoDs")));
	}

	[Fact]
	public async Task A_damaged_file_shows_its_problem_in_place_of_a_description()
	{
		var damaged = _panel.PathOf("damaged.bin");
		await File.WriteAllTextAsync(damaged, "{ nope", TestContext.Current.CancellationToken);
		_panel.Picker.Files.Enqueue(damaged);

		await Data.ChooseCommand.ExecuteAsync(null);

		Assert.Equal((false, false), (Data.IsAvailable, Data.HasRows));
		Assert.Contains(damaged, Data.Description);
	}

	[Fact]
	public void A_missing_file_says_how_to_get_the_data()
	{
		Data.Use(_panel.PathOf("missing.bin"));

		Assert.False(Data.IsAvailable);
		Assert.StartsWith(Wording.Of(MessageCode.NoFixerData, _panel.PathOf("missing.bin")), Data.Description);
	}

	[Fact]
	public void A_file_that_went_away_or_came_back_is_noticed()
	{
		var file = _panel.WriteData("mine.bin");
		Data.Use(file);

		File.Delete(file);
		Data.RefreshIfChanged();
		Assert.False(Data.IsAvailable);

		_panel.WriteData("mine.bin");
		Data.RefreshIfChanged();
		Assert.True(Data.IsAvailable);
	}

	private FixerDataViewModel Data => _panel.Model;
}
