using System.Text.Json.Nodes;

namespace ZZMI_Hub.Tests.Cli.Analysis;

[Trait("Area", "Cli")]
public sealed class OverrideAnalysisTests
{
	[Fact]
	public void Every_setting_of_an_override_is_listed_even_inside_an_if()
	{
		var settings = Override("""
			[TextureOverrideBody]
			HASH = 5b142999
			handling = skip
			if $x == 1
				match_priority = 3
			endif
			checktextureoverride = ib
			""")["settings"];

		AnalyzedFolder.AssertJson("""
			[
				{ "key": "hash", "value": "5b142999", "line": 2 },
				{ "key": "handling", "value": "skip", "line": 3 },
				{ "key": "match_priority", "value": "3", "line": 5 },
				{ "key": "CheckTextureOverride", "value": "ib", "line": 7 }
			]
			""", settings);
	}

	[Fact]
	public void An_override_tells_what_it_matches_and_where_that_is_written()
	{
		var body = Override("""

			[TextureOverrideBody]
			hash = 5b142999
			match_first_index = 30
			""");

		Assert.Equal(("5b142999", 30, null), ((string?)body["hash"], (int?)body["matchFirstIndex"], (int?)body["matchIndexCount"]));
		Assert.Equal((2, 3, 4, 0), ((int)body["line"]!, (int)body["hashLine"]!, (int)body["matchFirstIndexLine"]!, (int)body["matchIndexCountLine"]!));
	}

	[Fact]
	public void Resources_bound_by_a_command_list_belong_to_the_override_that_runs_it()
	{
		var bindings = Override("""
			[TextureOverrideBody]
			hash = 5b142999
			ib = ResourceBody
			if $part == 1
				run = CommandListBuffers
			endif

			[CommandListBuffers]
			if $sleeves == 1
				VB0 = ResourceLong
			else
				vb0 = ResourceShort
			endif
			""")["bindings"];

		AnalyzedFolder.AssertJson("""
			[
				{ "slot": "ib", "resource": "ResourceBody", "section": "TextureOverrideBody", "line": 3, "conditions": [] },
				{ "slot": "vb0", "resource": "ResourceLong", "section": "CommandListBuffers", "line": 10, "conditions": ["$part == 1", "$sleeves == 1"] },
				{ "slot": "vb0", "resource": "ResourceShort", "section": "CommandListBuffers", "line": 12, "conditions": ["$part == 1", "else"] }
			]
			""", bindings);
	}

	[Fact]
	public void Draws_come_with_their_numbers_and_conditions()
	{
		var draws = Override("""
			[TextureOverrideBody]
			hash = 5b142999
			if $x == 1
				drawindexed = 9, 3, 1
			elif $x == 2
				draw = 6, 2
			else
				drawindexed = auto
			endif
			""")["draws"];

		AnalyzedFolder.AssertJson("""
			[
				{ "kind": "Indexed", "count": 9, "start": 3, "baseVertex": 1, "section": "TextureOverrideBody", "conditions": ["$x == 1"], "line": 4 },
				{ "kind": "Vertices", "count": 6, "start": 2, "baseVertex": 0, "section": "TextureOverrideBody", "conditions": ["$x == 2"], "line": 6 },
				{ "kind": "IndexedAuto", "count": 0, "start": 0, "baseVertex": 0, "section": "TextureOverrideBody", "conditions": ["else"], "line": 8 }
			]
			""", draws);
	}

	private static JsonNode Override(string ini)
	{
		using var folder = new AnalyzedFolder(("mod.ini", ini));

		return folder.Mod("mod.ini")["overrides"]!.AsArray().Single()!;
	}
}
