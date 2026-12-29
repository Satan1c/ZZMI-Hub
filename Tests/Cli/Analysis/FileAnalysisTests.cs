using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Tests.Cli.Analysis;

[Trait("Area", "Cli")]
public sealed class FileAnalysisTests
{
	[Fact]
	public void The_sections_and_the_namespace_of_a_file_are_listed()
	{
		using var folder = new AnalyzedFolder(("mod.ini", "namespace = Mine\n\n[TextureOverrideA]\nhash = 12345678\n[ResourceA]\n[CommandListA]\n"));

		var mod = folder.Mod("mod.ini");

		Assert.Equal("Mine", (string?)mod["namespace"]);
		AnalyzedFolder.AssertJson("""
			[
				{ "name": "TextureOverrideA", "kind": "TextureOverride", "line": 3 },
				{ "name": "ResourceA", "kind": "Resource", "line": 5 },
				{ "name": "CommandListA", "kind": "CommandList", "line": 6 }
			]
			""", mod["sections"]);
	}

	[Fact]
	public void A_resource_tells_its_format_and_whether_its_file_is_there()
	{
		using var folder = new AnalyzedFolder(("mod.ini", """
			[ResourceHere]
			type = Buffer
			stride = 40
			filename = \body.buf

			[ResourceGone]
			type = Buffer
			format = DXGI_FORMAT_R32_UINT
			filename = gone.buf
			"""));
		File.WriteAllBytes(folder.PathOf("body.buf"), new byte[40]);

		var mod = folder.Mod("mod.ini");

		var expected = new JsonArray(
			new JsonObject { ["name"] = "ResourceHere", ["fileName"] = @"\body.buf", ["fullPath"] = folder.PathOf("body.buf"), ["exists"] = true, ["stride"] = 40 },
			new JsonObject { ["name"] = "ResourceGone", ["fileName"] = "gone.buf", ["fullPath"] = folder.PathOf("gone.buf"), ["exists"] = false, ["format"] = "DXGI_FORMAT_R32_UINT" });
		AnalyzedFolder.AssertJson(expected.ToJsonString(), mod["resources"]);
		Assert.Equal("ResourceGone", (string?)Assert.Single(Findings(mod, MessageCode.FileNotFound))["section"]);
	}

	[Fact]
	public void A_file_is_found_whatever_the_case_of_its_name()
	{
		using var folder = new AnalyzedFolder(("mod.ini", "[ResourceA]\ntype = Buffer\nstride = 40\nfilename = MESHES\\body.buf\n"));
		Directory.CreateDirectory(folder.PathOf("Meshes"));
		File.WriteAllBytes(folder.PathOf("Meshes/Body.BUF"), new byte[40]);

		Assert.True((bool)folder.Mod("mod.ini")["resources"]!.AsArray().Single()!["exists"]!);
	}

	[Fact]
	public void A_finding_tells_how_bad_it_is_and_where()
	{
		var finding = Assert.Single(Findings("[TextureOverrideA]\nhash = 12345678\n\n[TextureOverrideNoHash]\nhandling = skip\n", MessageCode.NoHash));

		Assert.Equal(("Warning", "TextureOverrideNoHash", 4), ((string?)finding["severity"], (string?)finding["section"], (int?)finding["line"]));
	}

	[Fact]
	public void A_finding_about_several_lines_names_them_all()
	{
		using var folder = new AnalyzedFolder(("mod.ini", """
			[TextureOverrideFaceA]
			hash = 2c000000
			match_first_index = 0
			CheckTextureOverride = ps-t3
			CheckTextureOverride = ps-t4
			Resource\ZZMI\Diffuse = ref ResourceDiffuse
			drawindexed = 5, 0, 0

			[ResourceDiffuse]
			"""));

		var finding = Assert.Single(Findings(folder.IdentifiedMod("mod.ini"), MessageCode.TextureChecksBreak));

		AnalyzedFolder.AssertJson("[4, 5]", finding["lines"]);
	}

	[Fact]
	public void A_problem_found_while_reading_is_named_once() =>
		Assert.Single(Findings("[TextureOverrideA]\nhash = 12345678\nif $x\n", MessageCode.MissingEndif));

	[Fact]
	public void An_analysis_does_not_claim_to_have_changed_anything()
	{
		const string ini = "[TextureOverrideA]\nhash = 12345678\nif $x == 1\n\tmatch_priority = 1\nendif\n";

		Assert.Single(Findings(ini, MessageCode.SettingInsideIf));
		Assert.Empty(Findings(ini, MessageCode.FlowRespelled));
	}

	private static List<JsonNode> Findings(string ini, MessageCode code)
	{
		using var folder = new AnalyzedFolder(("mod.ini", ini));

		return Findings(folder.Mod("mod.ini"), code);
	}

	private static List<JsonNode> Findings(JsonNode mod, MessageCode code) =>
		[.. mod["diagnostics"]!.AsArray().OfType<JsonNode>().Where(finding => (int)finding["message"]!["code"]! == (int)code)];
}
