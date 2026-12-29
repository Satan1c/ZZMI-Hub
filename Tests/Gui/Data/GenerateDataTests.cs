using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Gui.ViewModels.Data;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Data;

[Trait("Area", "Gui")]
public sealed class GenerateDataTests : IDisposable
{
	private readonly DataPanel _panel = new();

	public void Dispose() => _panel.Dispose();

	[Fact]
	public async Task Data_can_be_generated_from_a_clone_the_user_picks()
	{
		_panel.CommitCharacter();
		_panel.Picker.Folders.Enqueue(_panel.Assets.Clone);

		await Data.GenerateFromLocalCommand.ExecuteAsync(null);

		Assert.Equal((true, "1"), (Data.IsAvailable, _panel.Row("Characters")));
		Assert.Equal(Wording.Of(MessageCode.FixerDataGenerated, "1", Data.OutputPath), Data.Progress);
	}

	[Fact]
	public async Task Data_can_be_generated_from_the_repository_online()
	{
		_panel.CommitCharacter();

		await Data.GenerateFromGitHubCommand.ExecuteAsync(null);

		Assert.Equal((true, "1"), (Data.IsAvailable, _panel.Row("Characters")));
	}

	[Fact]
	public async Task Closing_the_picker_generates_nothing()
	{
		await Data.GenerateFromLocalCommand.ExecuteAsync(null);

		Assert.Equal((null, false), (Data.DataPath, Data.IsBusy));
		Assert.Equal(DataSource.Release, Data.Source);
	}

	[Fact]
	public async Task A_folder_that_is_not_a_clone_says_so_and_keeps_the_data_in_use()
	{
		var used = _panel.WriteData("mine.bin");
		Data.Use(used);
		var plain = Directory.CreateDirectory(_panel.PathOf("plain")).FullName;
		_panel.Picker.Folders.Enqueue(plain);

		await Data.GenerateFromLocalCommand.ExecuteAsync(null);

		Assert.Contains(plain, Data.Progress);
		Assert.Equal((used, false), (Data.DataPath, Data.IsBusy));
	}

	[Fact]
	public async Task The_update_button_repeats_the_last_way_without_asking_again()
	{
		_panel.CommitCharacter();
		_panel.Picker.Folders.Enqueue(_panel.Assets.Clone);
		await Data.GenerateFromLocalCommand.ExecuteAsync(null);
		File.Delete(Data.OutputPath);

		await Data.UpdateCommand.ExecuteAsync(null);

		Assert.True(File.Exists(Data.OutputPath));
		Assert.Empty(_panel.GitHub.Asked);
	}

	[Fact]
	public async Task A_remembered_clone_that_is_gone_is_asked_for_again()
	{
		_panel.CommitCharacter();
		(Data.Source, Data.AssetClone) = (DataSource.LocalClone, _panel.PathOf("gone"));
		_panel.Picker.Folders.Enqueue(_panel.Assets.Clone);

		await Data.UpdateCommand.ExecuteAsync(null);

		Assert.Equal((_panel.Assets.Clone, true), (Data.AssetClone, Data.IsAvailable));
	}

	[Fact]
	public async Task The_far_meshes_come_from_a_picked_clone_until_the_repository_online_is_chosen_again()
	{
		var online = Data.LodsOnGitHub.Label;
		_panel.Picker.Folders.Enqueue(_panel.PathOf("LoDs"));

		await Data.ChooseLodCloneCommand.ExecuteAsync(null);
		Assert.Equal((_panel.PathOf("LoDs"), new AssetSource.Local("LoDs").Label), (Data.LodClone, Data.LodsLabel));

		Data.UseGitHubLodsCommand.Execute(null);
		Assert.Equal((null, online), (Data.LodClone, Data.LodsLabel));
	}

	private FixerDataViewModel Data => _panel.Model;
}
