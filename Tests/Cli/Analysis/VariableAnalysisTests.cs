using System.Text.Json.Nodes;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli.Analysis;

[Trait("Area", "Cli")]
public sealed class VariableAnalysisTests
{
	private const string Library = """
		namespace = Lib
		[Constants]
		global persist $mode = 0
		global locked $fixed = 1
		[CommandListNext]
		$mode = ($mode + 1) % 3
		""";

	[Fact]
	public void A_variable_tells_its_scope_line_and_states()
	{
		using var folder = new AnalyzedFolder(("mod.ini", """
			[Constants]
			global $active = 0
			[CommandListA]
			local $tmp = 1
			$active = 1 - $active
			"""));

		AssertVariable("""{ "scope": "Global", "locked": false, "line": 2, "states": ["0", "1"], "fileLine": 0, "zzmi": false, "installed": false }""", folder, "$active");
		AssertVariable("""{ "scope": "Local", "locked": false, "line": 4, "states": [], "fileLine": 0, "zzmi": false, "installed": false }""", folder, "$tmp");
	}

	[Fact]
	public void A_file_without_variables_lists_none()
	{
		using var folder = new AnalyzedFolder(("mod.ini", "[ResourceA]\nfilename = a.buf\n"));

		Assert.Empty(folder.Mod("mod.ini")["variables"]!.AsArray());
	}

	[Fact]
	public void A_variable_of_another_namespace_is_described_where_it_is_declared()
	{
		using var folder = new AnalyzedFolder(("mod.ini", Using(@"$\Lib\mode == 2 && $\Lib\fixed")), ("lib.ini", Library));

		AssertVariable("""
			{ "scope": "Persist", "locked": false, "line": 0, "namespace": "Lib", "states": ["0", "1", "2"], "file": "lib.ini", "fileLine": 3, "zzmi": false, "installed": false }
			""", folder, @"$\Lib\mode");
		AssertVariable("""
			{ "scope": "Global", "locked": true, "line": 0, "namespace": "Lib", "states": [], "file": "lib.ini", "fileLine": 4, "zzmi": false, "installed": false }
			""", folder, @"$\Lib\fixed");
	}

	[Theory]
	[InlineData(@"$\Lib\missing", "Lib")]
	[InlineData(@"$\Gone\x", "Gone")]
	public void A_variable_that_no_file_declares_is_unknown(string name, string space)
	{
		using var folder = new AnalyzedFolder(("mod.ini", Using(name)), ("lib.ini", Library));

		AssertVariable($$"""{ "scope": "Unknown", "locked": false, "line": 0, "namespace": "{{space}}", "states": [], "fileLine": 0, "zzmi": false, "installed": false }""", folder, name);
	}

	[Fact]
	public void Files_of_one_namespace_share_their_variables()
	{
		using var folder = new AnalyzedFolder(
			("a.ini", "namespace = Shared\n[Constants]\nglobal locked $s = 0\n[CommandListA]\n$s = 1\n"),
			("b.ini", "namespace = Shared\n" + Using("$s")));

		AssertVariable("""{ "scope": "Global", "locked": true, "line": 0, "states": ["0", "1"], "file": "a.ini", "fileLine": 3, "zzmi": false, "installed": false }""", folder, "$s", "b.ini");
	}

	[Fact]
	public void A_variable_of_ZZMI_is_known_without_an_installation()
	{
		using var folder = new AnalyzedFolder(("mod.ini", Using(@"$\ShaderFixes\notification_timeout")));

		AssertVariable("""
			{ "scope": "Unknown", "locked": false, "line": 0, "namespace": "ShaderFixes", "states": [], "fileLine": 0, "zzmi": true, "installed": false }
			""", folder, @"$\ShaderFixes\notification_timeout");
		Assert.DoesNotContain(folder.Mod("mod.ini")["diagnostics"]!.AsArray(), finding => (string?)finding!["severity"] == "Error");
	}

	[Theory]
	[InlineData("Healthbar", false)]
	[InlineData("ShaderFixes", true)]
	public void A_variable_that_the_installation_declares_is_described_from_there(string space, bool zzmi)
	{
		using var folder = Installed($"namespace = {space}\n[Constants]\nglobal persist locked $notification_timeout = 0\n[CommandListA]\n$notification_timeout = 1\n", Using($@"$\{space}\notification_timeout"));

		AssertVariable($$"""
			{ "scope": "Persist", "locked": true, "line": 0, "namespace": "{{space}}", "states": ["0", "1"], "file": "d3dx_user.ini", "fileLine": 3, "zzmi": {{(zzmi ? "true" : "false")}}, "installed": true }
			""", folder, $@"$\{space}\notification_timeout");
	}

	[Fact]
	public void The_installation_can_declare_a_variable_for_a_file_by_its_path()
	{
		using var folder = Installed("namespace = mod.ini\n[Constants]\nglobal $x = 1\n", Using("$x"));

		Assert.True((bool)Variable(folder, "$x")["installed"]!);
	}

	[Theory]
	[InlineData("Extra/lib.ini", true)]
	[InlineData("Extra/OLD lib/lib.ini", false)]
	public void What_the_installation_excludes_declares_nothing(string file, bool known)
	{
		using var mods = new OutdatedMods();
		File.AppendAllText(Path.Combine(mods.Install, "d3dx.ini"), "\n[Include]\ninclude_recursive = Extra\nexclude_recursive = OLD*\n");
		mods.Write("../" + file, "namespace = Healthbar\n[Constants]\nglobal $x = 1\n");
		mods.Write("mod.ini", Using(@"$\Healthbar\x"));

		var report = JsonNode.Parse(HubProgram.Run("analyze", mods.Folder).Output)!;

		var variable = Assert.Single(report["mods"]!.AsArray().Single()!["variables"]!.AsArray())!;
		Assert.Equal(known, (bool)variable["installed"]!);
	}

	private static AnalyzedFolder Installed(string library, string mod) =>
		new(("d3dx.ini", "[Include]\ninclude = d3dx_user.ini\n"), ("d3dx_user.ini", library), ("mod.ini", mod));

	private static string Using(string condition) => $"[CommandListUse]\nif {condition} == 1\n\trun = CommandListB\nendif\n\n[CommandListB]\n";

	private static JsonNode Variable(AnalyzedFolder folder, string name, string file = "mod.ini") =>
		folder.Mod(file)["variables"]!.AsArray().Single(variable => (string?)variable!["name"] == name)!;

	private static void AssertVariable(string expected, AnalyzedFolder folder, string name, string file = "mod.ini")
	{
		var variable = Variable(folder, name, file).AsObject();
		variable.Remove("name");

		AnalyzedFolder.AssertJson(expected, variable);
	}
}
