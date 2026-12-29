using System.Text.Json;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class CatalogTests
{
	[Fact]
	public void Every_tool_is_listed_with_its_options()
	{
		var run = HubProgram.Run("tools");

		Assert.Equal(0, run.ExitCode);
		foreach (var tool in Catalog().GetProperty("tools").EnumerateArray())
		{
			Assert.Contains($"\n{Id(tool)}", "\n" + run.Output);
			foreach (var option in tool.GetProperty("options").EnumerateArray())
				Assert.Contains($"--{option.GetProperty("name").GetString()}", run.Output);
		}
	}

	[Fact]
	public void The_json_list_tells_which_tools_only_report()
	{
		var reporting = Catalog().GetProperty("tools").EnumerateArray().Where(tool => !tool.GetProperty("changesFiles").GetBoolean()).Select(Id);

		Assert.Equal(["info", "lint"], reporting);
	}

	[Fact]
	public void The_json_list_has_the_choices_and_default_of_an_option()
	{
		var texcoord = Catalog().GetProperty("tools").EnumerateArray().Single(tool => Id(tool) == "texcoord");
		var mode = texcoord.GetProperty("options").EnumerateArray().Single(option => option.GetProperty("name").GetString() == "mode");

		Assert.Equal("Choice", mode.GetProperty("kind").GetString());
		Assert.Equal("convert", mode.GetProperty("default").GetString());
		Assert.Equal(["convert", "declare"], mode.GetProperty("choices").EnumerateArray().Select(choice => choice.GetString()));
	}

	[Fact]
	public void The_json_list_has_what_a_preset_runs()
	{
		var fix = Catalog().GetProperty("presets").EnumerateArray().Single(preset => Id(preset) == "fix");

		Assert.False(fix.GetProperty("isUser").GetBoolean());
		Assert.Equal(["format", "split", "texcoord", "blend", "hash"], fix.GetProperty("tools").EnumerateArray().Select(tool => tool.GetString()));
	}

	[Fact]
	public void Every_message_has_a_code_of_its_own_and_a_text()
	{
		var run = HubProgram.Run("messages");

		var messages = JsonElement.Parse(run.Output).EnumerateArray().ToList();
		Assert.Equal(0, run.ExitCode);
		Assert.Equal(messages.Count, messages.Select(message => message.GetProperty("code").GetInt32()).Distinct().Count());
		Assert.Contains(messages, message => message.GetProperty("name").GetString() == "PathMissing" && message.GetProperty("code").GetInt32() == 40410);
		Assert.All(messages, message => Assert.NotEqual("", message.GetProperty("template").GetString()));
	}

	private static JsonElement Catalog() => JsonElement.Parse(HubProgram.Run("tools", "--json").Output);

	private static string Id(JsonElement entry) => entry.GetProperty("id").GetString()!;
}
