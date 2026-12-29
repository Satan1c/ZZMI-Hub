using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Tools;

[Trait("Area", "Gui")]
public sealed class BufferPickerTests
{
	private static readonly ResourceChoice HairPosition = new("ResourceHairPosition", 40, "Nova/mod.ini", BufferKind.Position);
	private static readonly ResourceChoice HairBlend = new("ResourceHairBlend", 32, "Nova/mod.ini", BufferKind.Blend);
	private static readonly ResourceChoice BodyBlend = new("ResourceBodyBlend", 32, "Vega/mod.ini", BufferKind.Blend);

	[Fact]
	public void Buffers_are_grouped_by_mod()
	{
		var picker = Picker();

		Assert.Equal([("Nova/mod.ini", 2), ("Vega/mod.ini", 1)], picker.Groups.Select(g => (g.Mod, g.Buffers.Count)));
	}

	[Fact]
	public void A_buffer_shows_without_the_word_all_names_start_with()
	{
		Assert.Equal("HairBlend", HairBlend.Display);
	}

	[Fact]
	public void An_option_for_one_kind_lists_only_that_kind()
	{
		var picker = Picker(BufferKind.Blend);

		Assert.Equal([HairBlend, BodyBlend], picker.Groups.SelectMany(g => g.Buffers));
		Assert.Empty(picker.Filters);
	}

	[Fact]
	public void The_kind_filter_narrows_the_list()
	{
		var picker = Picker();

		picker.Filters.Single(f => f.Kind == BufferKind.Position).IsOn = true;

		Assert.Equal([HairPosition], picker.Groups.SelectMany(g => g.Buffers));
	}

	[Theory]
	[InlineData("vega")]
	[InlineData("bodyblend")]
	public void The_search_finds_a_buffer_by_its_mod_or_name_and_opens_the_group(string query)
	{
		var picker = Picker();

		picker.Query = query;

		var group = Assert.Single(picker.Groups);
		Assert.True(group.IsExpanded);
		Assert.Equal([BodyBlend], group.Buffers);
	}

	[Fact]
	public void A_picked_buffer_folds_the_list_until_it_is_changed()
	{
		var picker = Picker();
		Assert.True(picker.IsBrowsing);

		picker.PickCommand.Execute(HairBlend);
		Assert.Equal((false, "ResourceHairBlend"), (picker.IsBrowsing, picker.Value));

		picker.ChangeCommand.Execute(null);
		Assert.True(picker.IsBrowsing);
	}

	[Fact]
	public void The_pick_survives_a_new_scan_that_still_lists_the_buffer()
	{
		var selection = SampleCatalog.Selection();
		selection.Restore(["bones"], new Dictionary<string, string> { ["bones.manual"] = "on" });
		selection.SetResources([HairBlend, BodyBlend]);
		var picker = selection.Of<ResourceOptionViewModel>("bones.buffer");
		picker.PickCommand.Execute(HairBlend);

		selection.SetResources([BodyBlend, HairBlend with { Stride = 36 }]);
		Assert.Equal(36, picker.Selected!.Stride);

		selection.SetResources([]);
		Assert.False(picker.IsSet);
	}

	private static ResourceOptionViewModel Picker(BufferKind kind = BufferKind.Any) =>
		new(SampleCatalog.Option("buffer", ToolOptionKind.Resource) with { Buffer = kind }, [HairPosition, HairBlend, BodyBlend]);
}
