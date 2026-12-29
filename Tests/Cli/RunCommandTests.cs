using System.Text.Json;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class RunCommandTests
{
	private const string NeedsFormatFirst = "[TextureOverrideVegaBodyIB]\nhash = 2a010000 ; old\nhandling = skip\n";

	[Theory]
	[InlineData("format,hash")]
	[InlineData("format+hash")]
	[InlineData("format, hash")]
	public void Several_tools_run_together(string tools)
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = HubProgram.Run("run", tools, mods.Folder, "--data", mods.Data);

		Assert.Equal(0, run.ExitCode);
		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Tools_run_in_the_order_they_depend_on_each_other()
	{
		using var mods = new OutdatedMods();
		mods.Write("mod.ini", NeedsFormatFirst);

		HubProgram.Run("run", "hash,format", mods.Folder, "--data", mods.Data);

		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Reports_and_changes_can_be_asked_for_together()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = HubProgram.Run("run", "info,hash", mods.Folder, "--data", mods.Data, "--json");

		using var report = JsonDocument.Parse(run.Output);
		Assert.False(report.RootElement.GetProperty("readOnly").GetBoolean());
		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void An_unknown_tool_is_named_and_none_runs()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = HubProgram.Run("run", "hash,hsah", mods.Folder, "--data", mods.Data);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("hsah", run.Output);
		Assert.False(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Without_a_tool_there_is_nothing_to_run() => Assert.Equal(1, HubProgram.Run("run").ExitCode);
}
