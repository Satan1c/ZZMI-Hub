using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Tools;

[Trait("Area", "Gui")]
public sealed class ToolSelectionTests
{
	[Fact]
	public void The_first_preset_is_applied_with_its_options()
	{
		var selection = SampleCatalog.Selection(SampleCatalog.Preset(["fix"], ("mode", "Y"), ("loud", "")));

		Assert.Equal(["fix"], selection.SelectedIds);
		Assert.Equal("y", selection.Settings()["fix.mode"]);
		Assert.Contains("fix.loud", selection.Settings().Keys);
	}

	[Fact]
	public void A_preset_replaces_what_was_ticked_and_set_before()
	{
		var selection = SampleCatalog.Selection(SampleCatalog.Preset(["fix", "report"], ("fix.mode", "y")));
		selection.Tick("bones", "report");
		selection.Of<TextOptionViewModel>("report.name").Text = "mine";

		selection.Presets.Single().ApplyCommand.Execute(null);

		Assert.Equal(["fix", "report"], selection.SelectedIds);
		Assert.Equal("y", selection.Settings()["fix.mode"]);
		Assert.DoesNotContain("report.name", selection.Settings().Keys);
	}

	[Fact]
	public void A_preset_value_for_one_tool_wins_over_its_value_for_all()
	{
		var selection = SampleCatalog.Selection(SampleCatalog.Preset(["fix", "report"], ("report.mode", "y"), ("mode", "x")));

		Assert.Equal(("x", "y"), (selection.Settings()["fix.mode"], selection.Settings()["report.mode"]));
	}

	[Fact]
	public void Only_the_options_of_ticked_tools_show_and_their_values_survive_unticking()
	{
		var selection = SampleCatalog.Selection();
		selection.Tick("report");
		selection.Of<TextOptionViewModel>("report.name").Text = "  hair  ";

		selection.Tick();
		Assert.False(selection.HasOptions);
		Assert.Empty(selection.Settings());

		selection.Tick("report");
		Assert.Equal("hair", selection.Settings()["report.name"]);
	}

	[Fact]
	public void Tools_with_the_same_option_keep_their_own_values()
	{
		var selection = SampleCatalog.Selection();
		selection.Tick("fix", "report");

		selection.Of<ChoiceOptionViewModel>("fix.mode").Selected = "y";

		Assert.Equal(("y", "x"), (selection.Settings()["fix.mode"], selection.Settings()["report.mode"]));
	}

	[Fact]
	public void An_option_shows_once_what_it_needs_is_set()
	{
		var selection = SampleCatalog.Selection();
		selection.Tick("bones");
		selection.SetResources([new ResourceChoice("ResourceHairBlend", 32)]);
		Assert.Equal(["manual", "mode"], Shown(selection));

		selection.Of<FlagOptionViewModel>("bones.manual").IsOn = true;
		Assert.Equal(["manual", "buffer"], Shown(selection));

		selection.Of<ResourceOptionViewModel>("bones.buffer").PickCommand.Execute(selection.Resources[0]);
		Assert.Equal(["manual", "buffer", "pairs"], Shown(selection));

		selection.Of<FlagOptionViewModel>("bones.manual").IsOn = false;
		Assert.Equal(["manual", "mode"], Shown(selection));
	}

	[Fact]
	public void A_hidden_option_does_not_reach_the_run()
	{
		var selection = SampleCatalog.Selection();
		selection.Tick("bones");
		selection.SetResources([new ResourceChoice("ResourceHairBlend", 32)]);
		selection.Of<FlagOptionViewModel>("bones.manual").IsOn = true;
		selection.Of<ResourceOptionViewModel>("bones.buffer").PickCommand.Execute(selection.Resources[0]);

		selection.Of<FlagOptionViewModel>("bones.manual").IsOn = false;

		Assert.Equal(["bones.mode"], selection.Settings().Keys);
	}

	[Fact]
	public void The_cog_of_a_tool_ticks_it_and_opens_its_options()
	{
		var selection = SampleCatalog.Selection();
		ToolOptionsViewModel? opened = null;
		selection.OptionsOpened += section => opened = section;

		selection.Tools.Single(t => t.Id == "report").OpenOptionsCommand.Execute(null);

		Assert.Equal(["report"], selection.SelectedIds);
		Assert.Same(selection.Sections.Single(), opened);
		Assert.True(opened!.IsExpanded);
	}

	[Fact]
	public void An_on_off_choice_is_a_switch_that_can_be_turned_off()
	{
		var selection = SampleCatalog.Selection();
		selection.Tick("fix");
		var prune = selection.Of<SwitchOptionViewModel>("fix.prune");
		Assert.True(prune.IsOn);

		prune.IsOn = false;

		Assert.Equal("off", selection.Settings()["fix.prune"]);
	}

	[Fact]
	public void Remembered_values_come_back_even_for_a_tool_ticked_later()
	{
		var first = SampleCatalog.Selection();
		first.Tick("fix", "report");
		first.Of<TextOptionViewModel>("report.name").Text = "hair";
		first.Of<SwitchOptionViewModel>("fix.prune").IsOn = false;
		first.Tick("fix");
		var (tools, options) = first.Remembered();

		var second = SampleCatalog.Selection();
		second.Restore(tools, options);
		Assert.Equal(["fix"], second.SelectedIds);
		Assert.Equal("off", second.Settings()["fix.prune"]);

		second.Tick("report");
		Assert.Equal("hair", second.Settings()["report.name"]);
	}

	[Fact]
	public void A_flag_turned_off_stays_off_over_a_preset_that_turns_it_on()
	{
		var preset = SampleCatalog.Preset(["fix"], ("loud", ""));
		var first = SampleCatalog.Selection(preset);
		first.Of<FlagOptionViewModel>("fix.loud").IsOn = false;
		var (tools, options) = first.Remembered();

		var second = SampleCatalog.Selection(preset);
		second.Restore(tools, options);

		Assert.False(second.Of<FlagOptionViewModel>("fix.loud").IsOn);
	}

	[Fact]
	public void A_remembered_buffer_waits_until_its_mod_is_listed()
	{
		var selection = SampleCatalog.Selection();
		selection.Restore(["bones"], new Dictionary<string, string> { ["bones.manual"] = "on", ["bones.buffer"] = "ResourceB" });
		var picker = selection.Of<ResourceOptionViewModel>("bones.buffer");
		Assert.Equal("ResourceB", selection.Remembered().Options["bones.buffer"]);

		selection.SetResources([new ResourceChoice("ResourceA", 8), new ResourceChoice("ResourceB", 8)]);

		Assert.Equal("ResourceB", picker.Value);
	}

	[Fact]
	public void Tools_that_only_report_make_a_run_read_only()
	{
		var selection = SampleCatalog.Selection();

		selection.Tick("report");
		Assert.True(selection.IsReadOnly);

		selection.Tick("report", "fix");
		Assert.False(selection.IsReadOnly);
	}

	private static IEnumerable<string> Shown(ToolSelectionViewModel selection) => selection.Sections.Single().Shown.Select(o => o.Name);
}
