using ZZMI_Hub.Gui.ViewModels.Mods;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Mods;

[Trait("Area", "Gui")]
public sealed class ModListTests : IDisposable
{
	private readonly Hub _hub = new("hash");

	public void Dispose() => _hub.Dispose();

	[Fact]
	public async Task Every_mod_of_a_chosen_folder_starts_ticked()
	{
		await Add("One", "Two");

		Assert.All(Roots, r => Assert.True(r.IsChecked));
		Assert.Equal((2, false), (List.SelectedCount, List.NoneSelected));
	}

	[Fact]
	public async Task Mods_sort_by_name_whatever_their_case()
	{
		await Add("beta", "Alpha", "Gamma");

		Assert.Equal(["Alpha", "beta", "Gamma"], Roots.Select(r => r.Name));
	}

	[Fact]
	public async Task A_mod_deep_in_lone_folders_is_one_row()
	{
		await Add("Characters/Vega/v2");

		Assert.Equal("Characters/Vega/v2", Assert.Single(Roots).Name);
	}

	[Fact]
	public async Task A_folder_of_mods_opens_and_a_mod_of_several_inis_stays_closed()
	{
		await Add("Characters/Nova", "Characters/Vega");
		File.Copy(Path.Combine(_hub.Mods, "Characters", "Vega", SampleMod.FileName), Path.Combine(_hub.Mods, "Characters", "Vega", "extra.ini"));

		await Rescan();

		var characters = Assert.Single(Roots);
		var vega = characters.Children.Single(c => c.Name == "Vega");
		Assert.Equal((true, false), (characters.IsExpanded, vega.IsExpanded));
		Assert.Equal(["extra", "mod"], vega.Children.Select(c => c.Name));
	}

	[Fact]
	public async Task A_folder_ticks_and_unticks_everything_inside()
	{
		await Add("Characters/Nova", "Characters/Vega", "Other");
		var characters = Roots.Single(r => r.Name == "Characters");

		characters.IsChecked = false;
		Assert.Equal(1, List.SelectedCount);

		characters.IsChecked = true;
		Assert.Equal(3, List.SelectedCount);
	}

	[Fact]
	public async Task A_folder_with_only_some_mods_ticked_is_half_ticked_and_a_click_clears_it()
	{
		await Add("Characters/Nova", "Characters/Vega");
		var characters = Assert.Single(Roots);

		characters.Children[0].IsChecked = false;
		Assert.Null(characters.IsChecked);

		characters.IsChecked = null;
		Assert.True(List.NoneSelected);
	}

	[Fact]
	public async Task All_and_none_tick_every_mod()
	{
		await Add("Characters/Nova", "Characters/Vega", "Other");

		List.SelectNoneCommand.Execute(null);
		Assert.True(List.NoneSelected);

		List.SelectAllCommand.Execute(null);
		Assert.Equal(3, List.SelectedCount);
	}

	[Fact]
	public async Task A_new_folder_replaces_the_list()
	{
		await Add("One");

		await _hub.Choose(_hub.PathOf("missing"));

		Assert.False(List.HasMods);
	}

	private ModListViewModel List => _hub.Model.Mods;

	private IReadOnlyList<ModNode> Roots => List.Roots;

	private async Task Add(params string[] mods)
	{
		foreach (var mod in mods)
			_hub.AddMod(mod.Split('/'));

		await _hub.Choose(_hub.Mods);
	}

	private async Task Rescan()
	{
		await _hub.Choose("");
		await _hub.Choose(_hub.Mods);
	}
}
