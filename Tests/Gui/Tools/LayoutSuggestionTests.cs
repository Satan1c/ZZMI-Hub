using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Tools;

[Trait("Area", "Gui")]
public sealed class LayoutSuggestionTests : IDisposable
{
	private readonly Hub _hub = new("blend");

	public void Dispose() => _hub.Dispose();

	[Fact]
	public async Task A_picked_buffer_gets_its_layouts_from_the_game_data()
	{
		_hub.AddMod("Vega");
		var (section, picker) = await ByHand("texcoord", "ResourceVegaBodyTexcoord");

		await section.Filling;

		Assert.True(picker.IsSet);
		Assert.All(section.Shown.OfType<LayoutOptionViewModel>(), l => Assert.Equal(8, l.Stride));
		Assert.Contains("Vega", section.FillNote);
	}

	[Fact]
	public async Task A_buffer_nobody_knows_asks_to_fill_the_layouts_in()
	{
		SampleMod.Write(Path.Combine(_hub.Mods, "Unknown"), """
			[TextureOverrideThing]
			hash = 99999999
			vb1 = ResourceThing

			[ResourceThing]
			type = Buffer
			stride = 7
			filename = Thing.buf
			""");
		var (section, _) = await ByHand("texcoord", "ResourceThing");

		await section.Filling;

		Assert.Equal(Wording.Of(MessageCode.LayoutNotWorkedOut), section.FillNote);
	}

	[Fact]
	public async Task Game_data_that_cannot_be_found_is_named()
	{
		_hub.AddMod("Vega");
		File.Delete(_hub.Data);
		var (section, _) = await ByHand("texcoord", "ResourceVegaBodyTexcoord");

		await section.Filling;

		Assert.Equal(Wording.Of(MessageCode.NoFixerData, _hub.Data), section.FillNote);
	}

	[Fact]
	public async Task A_late_answer_for_a_buffer_picked_over_is_dropped()
	{
		_hub.AddMod("First");
		_hub.AddMod("Second");
		var (section, picker) = await ByHand("texcoord");
		var buffers = picker.Groups.SelectMany(g => g.Buffers).ToList();
		var late = new TaskCompletionSource<ApiLayoutSuggestion?>();
		_hub.Model.Selection.SuggestLayouts = (buffer, _) => buffer == buffers[0] ? late.Task : Task.FromResult<ApiLayoutSuggestion?>(null);

		picker.PickCommand.Execute(buffers[0]);
		var overtaken = section.Filling;
		picker.PickCommand.Execute(buffers[1]);
		late.SetResult(new("COLOR0:R8G8B8A8_UNORM", "COLOR0:R8G8B8A8_UNORM", ApiMessage.From(Message.Of(MessageCode.LayoutsFromFixerData, "Vega"))));
		await overtaken;

		Assert.All(section.Shown.OfType<LayoutOptionViewModel>(), l => Assert.False(l.IsSet));
	}

	private async Task<(ToolOptionsViewModel Section, ResourceOptionViewModel Picker)> ByHand(string tool, string buffer)
	{
		var (section, picker) = await ByHand(tool);
		picker.PickCommand.Execute(picker.Groups.SelectMany(g => g.Buffers).Single(b => b.Name == buffer));

		return (section, picker);
	}

	private async Task<(ToolOptionsViewModel Section, ResourceOptionViewModel Picker)> ByHand(string tool)
	{
		await _hub.Choose(_hub.Mods);
		_hub.Model.Selection.Tick(tool);
		_hub.Model.Selection.Of<FlagOptionViewModel>($"{tool}.manual").IsOn = true;

		return (_hub.Model.Selection.Sections.Single(), _hub.Model.Selection.Of<ResourceOptionViewModel>($"{tool}.resource"));
	}
}
