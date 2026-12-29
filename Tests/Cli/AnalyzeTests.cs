using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class AnalyzeTests
{
	[Fact]
	public void An_analysis_tells_what_a_mod_changes_and_how_old_it_is()
	{
		using var mods = new OutdatedMods("mod.ini");
		var before = mods.Files();

		var mod = Assert.Single(Mods(mods.Run("analyze")));

		var component = Assert.Single(mod.GetProperty("components").EnumerateArray());
		Assert.Equal(("Vega", "Body"), (component.GetProperty("character").GetString(), component.GetProperty("component").GetString()));
		Assert.False(component.GetProperty("upToDate").GetBoolean());
		Assert.Equal(OutdatedMods.OldHash, mod.GetProperty("overrides")[0].GetProperty("hash").GetString());
		FileSet.AssertEqual(before, mods.Files());
	}

	[Fact]
	public void An_analysis_names_the_lines_with_problems()
	{
		using var mods = new OutdatedMods();
		mods.Write("mod.ini", "[TextureOverrideA]\nhash = 12345678\nif $x\n");

		var problem = Mods(mods.Run("analyze"))[0].GetProperty("diagnostics")[0];

		Assert.Equal((int)MessageCode.MissingEndif, problem.GetProperty("message").GetProperty("code").GetInt32());
		Assert.Equal(3, problem.GetProperty("line").GetInt32());
	}

	[Fact]
	public void Without_identifying_no_data_is_needed()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = HubProgram.Run("analyze", mods.Folder, "--no-identify");

		Assert.Equal(0, run.ExitCode);
		Assert.False(Assert.Single(Mods(run)).TryGetProperty("components", out _));
	}

	[Fact]
	public void Without_identifying_given_data_is_left_unused()
	{
		using var mods = new OutdatedMods("mod.ini");

		var run = mods.Run("analyze", "--no-identify");

		Assert.False(Assert.Single(Mods(run)).TryGetProperty("components", out _));
	}

	[Fact]
	public void Only_the_named_mods_are_analyzed()
	{
		using var mods = new OutdatedMods("one.ini", "two.ini", "three.ini");

		var run = mods.Run("analyze", "--mod", "one.ini", "--mod", "two.ini");

		Assert.Equal([mods.PathOf("one.ini"), mods.PathOf("two.ini")], Mods(run).Select(mod => mod.GetProperty("path").GetString()).Order());
	}

	[Fact]
	public void Disabled_mods_are_analyzed_on_request()
	{
		using var mods = new OutdatedMods("DISABLED.ini");

		Assert.Empty(Mods(mods.Run("analyze")));
		Assert.Single(Mods(mods.Run("analyze", "--include-disabled")));
	}

	[Fact]
	public void A_missing_folder_is_an_error_in_the_report()
	{
		using var mods = new OutdatedMods();

		var run = HubProgram.Run("analyze", mods.PathOf("missing"));

		Assert.Equal(1, run.ExitCode);
		Assert.Equal((int)MessageCode.PathMissing, JsonElement.Parse(run.Output).GetProperty("error").GetProperty("code").GetInt32());
	}

	private static List<JsonElement> Mods(RunOutcome run) => [.. JsonElement.Parse(run.Output).GetProperty("mods").EnumerateArray()];
}
