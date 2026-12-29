using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Tests.Cli.Analysis;

[Trait("Area", "Cli")]
public sealed class ComponentAnalysisTests
{
	[Fact]
	public void An_outdated_component_tells_its_version_and_what_fixing_it_takes()
	{
		var component = Assert.Single(Components("2a010000"));

		Assert.Equal(("Vega", "Body"), ((string?)component["character"], (string?)component["component"]));
		Assert.Equal((0, 1, false), ((int)component["version"]!, (int)component["latestVersion"]!, (bool)component["upToDate"]!));
		Assert.Equal((int)MessageCode.Outdated, (int)component["status"]!["code"]!);
		Assert.NotEmpty(component["work"]!.AsArray());
	}

	[Fact]
	public void A_component_of_the_current_version_needs_no_work()
	{
		var component = Assert.Single(Components("2a000000"));

		Assert.True((bool)component["upToDate"]!);
		Assert.Empty(component["work"]!.AsArray());
	}

	[Fact]
	public void The_mesh_seen_from_afar_comes_with_its_level()
	{
		var component = Assert.Single(Components("1a100001"));

		Assert.Equal(("Nova", "Body", 1, true), ((string?)component["character"], (string?)component["component"], (int?)component["lod"], (bool)component["upToDate"]!));
	}

	[Fact]
	public void A_file_for_several_characters_says_so()
	{
		var mod = Mod("1a000001", "2a000001");

		Assert.Equal(2, mod["components"]!.AsArray().Count);
		AnalyzedFolder.AssertJson($$"""{ "code": {{(int)MessageCode.MadeForSeveral}}, "args": ["Nova, Vega"] }""", mod["mixed"]);
	}

	[Fact]
	public void An_unknown_mesh_is_advice_and_not_a_problem()
	{
		var finding = Mod("feed0001")["diagnostics"]!.AsArray().Single(d => (int)d!["message"]!["code"]! == (int)MessageCode.MeshHashesUnknown);

		Assert.Equal("Info", (string?)finding!["severity"]);
	}

	[Fact]
	public void Without_data_the_file_is_still_read_and_a_note_says_what_is_missing()
	{
		using var folder = new AnalyzedFolder(("mod.ini", "[TextureOverrideA]\nhash = 2a010000\n"));

		var report = folder.Report("--data", folder.PathOf("none.bin"));

		var note = report["notes"]!.AsArray().Single(n => (int)n!["code"]! == (int)MessageCode.NotIdentified);
		Assert.Equal((int)MessageCode.NoFixerData, (int)note!["cause"]!["code"]!);
		Assert.Single(report["mods"]![0]!["overrides"]!.AsArray());
		Assert.Null(report["mods"]![0]!["components"]);
	}

	private static IEnumerable<JsonNode> Components(string hash) => Mod(hash)["components"]!.AsArray().OfType<JsonNode>();

	private static JsonNode Mod(params string[] hashes)
	{
		using var folder = new AnalyzedFolder(("mod.ini", string.Concat(hashes.Select(hash => $"[TextureOverride{hash}]\nhash = {hash}\nvb0 = null\ndraw = 3, 0\n"))));

		return folder.IdentifiedMod("mod.ini");
	}
}
