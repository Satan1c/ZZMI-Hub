using System.Text.Json;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class ReportingToolTests
{
	[Theory]
	[InlineData("info")]
	[InlineData("lint")]
	public void A_tool_that_only_reports_changes_nothing(string tool)
	{
		using var mods = new OutdatedMods("mod.ini");
		var before = mods.Files();

		var run = mods.Run(tool, "--json");

		using var report = JsonDocument.Parse(run.Output);
		Assert.Equal(0, run.ExitCode);
		Assert.True(report.RootElement.GetProperty("readOnly").GetBoolean());
		Assert.NotEmpty(RunReport.Read(run.Output));
		FileSet.AssertEqual(before, mods.Files());
	}

	[Fact]
	public void A_finding_names_its_section_and_line()
	{
		using var mods = new OutdatedMods();
		mods.Write("mod.ini", "[TextureOverrideA]\nhash = 12345678\n\nif $x\n");

		Assert.Matches(@"TextureOverrideA[^\d\n]*4[^\d\n]*\$x", mods.Run("lint").Output);
	}

	[Fact]
	public void Info_tells_the_character_and_that_an_update_is_needed()
	{
		using var mods = new OutdatedMods("mod.ini");

		var before = mods.Run("info").Output;
		mods.Run("hash");
		var after = mods.Run("info").Output;

		Assert.Contains("Vega/Body", before);
		Assert.Contains("Vega/Body", after);
		Assert.NotEqual(before, after);
	}
}
