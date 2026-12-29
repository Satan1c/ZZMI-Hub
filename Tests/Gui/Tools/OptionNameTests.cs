using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Tools;

[Trait("Area", "Gui")]
public sealed class OptionNameTests
{
	private const string CommandLineMark = "--";

	[Fact]
	public async Task A_run_without_a_needed_value_names_the_option_as_the_window_shows_it()
	{
		using var hub = new Hub("layout");
		hub.AddMod("Vega");
		await hub.Choose(hub.Mods);

		await hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Equal(Wording.Of(MessageCode.OptionNeedsValueInGui, "resource"), hub.Model.Report!.Error);
		Assert.DoesNotContain(CommandLineMark, hub.Model.Report.Error);
	}

	[Theory]
	[InlineData(MessageCode.OptionRequired)]
	[InlineData(MessageCode.OptionNeedsValue)]
	[InlineData(MessageCode.OptionNotAChoice)]
	[InlineData(MessageCode.OptionInvalid)]
	public void A_message_about_an_option_does_not_show_it_as_the_command_line_takes_it(MessageCode code)
	{
		var text = Wording.Of(code, "resource", "a, b");

		Assert.Contains("resource", text);
		Assert.DoesNotContain(CommandLineMark, text);
	}

	[Fact]
	public void No_option_is_described_with_the_command_line() =>
		Assert.All(HubApi.Tools().Tools.SelectMany(tool => tool.Options), option => Assert.DoesNotContain(CommandLineMark, option.Description));
}
