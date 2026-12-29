using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Cli.Native;

[Trait("Area", "Cli")]
public sealed class NativeLibraryTests
{
	private static readonly string[] HashTool = ["hash"];
	private static readonly string[] SecondMod = ["two.ini"];

	[Fact]
	public void The_library_has_the_version_of_the_program() =>
		Assert.Contains(NativeLibrary.Call("zzmi_version"), HubProgram.Run("--version").Output);

	[Fact]
	public void The_tools_come_with_their_options_and_presets()
	{
		var catalog = JsonNode.Parse(NativeLibrary.Call("zzmi_tools"))!;

		var format = catalog["tools"]!.AsArray().Single(tool => (string?)tool!["id"] == "format");
		Assert.Contains(format!["options"]!.AsArray(), option => (string?)option!["kind"] == "Choice");
		Assert.Contains(catalog["presets"]!.AsArray(), preset => (string?)preset!["id"] == "fix");
	}

	[Fact]
	public void A_run_changes_the_mods_and_keeps_backups_unless_told_otherwise()
	{
		using var mods = new OutdatedMods("mod.ini");

		var report = Run(new { path = mods.Folder, tools = HashTool, dataPath = mods.Data });

		Assert.True(mods.IsUpdated("mod.ini"));
		Assert.Equal(OutdatedMods.Ini, mods.Read("mod.ini.back"));
		Assert.Equal((false, false), ((bool)report["readOnly"]!, (bool)report["dryRun"]!));
		Assert.Equal([mods.PathOf("mod.ini")], Texts(report["written"]));
		Assert.Equal([mods.PathOf("mod.ini.back")], Texts(report["backedUp"]));
	}

	[Fact]
	public void A_run_reports_each_change_with_its_step_and_place()
	{
		using var mods = new OutdatedMods("mod.ini");

		var mod = Assert.Single(Run(new { path = mods.Folder, tools = HashTool, dataPath = mods.Data })["mods"]!.AsArray());

		var change = mod!["entries"]!.AsArray().Single(entry => (int)entry!["message"]!["code"]! == (int)MessageCode.HashUpdated);
		Assert.Equal(mods.PathOf("mod.ini"), (string?)mod["path"]);
		Assert.Equal(("Change", "hash", "TextureOverrideVegaBodyIB"), ((string?)change!["level"], (string?)change["step"], (string?)change["subject"]));
	}

	[Fact]
	public void A_dry_run_writes_nothing()
	{
		using var mods = new OutdatedMods("mod.ini");
		var before = mods.Files();

		var report = Run(new { path = mods.Folder, tools = HashTool, dataPath = mods.Data, dryRun = true });

		Assert.True((bool)report["dryRun"]!);
		FileSet.AssertEqual(before, mods.Files());
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Backups_are_refreshed_only_on_request(bool refresh)
	{
		using var mods = new OutdatedMods("mod.ini");
		new StepRun(mods).ThenAll(StepActions.Edit).Commit();
		var edited = mods.Read("mod.ini");

		Run(new { path = mods.Folder, tools = HashTool, dataPath = mods.Data, refreshBackups = refresh });

		Assert.Equal(refresh ? edited : OutdatedMods.Ini, mods.Read("mod.ini.back"));
	}

	[Fact]
	public void Only_the_named_mods_are_changed()
	{
		using var mods = new OutdatedMods("one.ini", "two.ini");

		Run(new { path = mods.Folder, tools = HashTool, dataPath = mods.Data, mods = SecondMod });

		Assert.Equal((false, true), (mods.IsUpdated("one.ini"), mods.IsUpdated("two.ini")));
	}

	[Theory]
	[InlineData("""{ "tools": ["nope"] }""", MessageCode.UnknownTools)]
	[InlineData("""{ "tools": [] }""", MessageCode.NoTools)]
	[InlineData("""{ "path": "/no/such/folder", "tools": ["lint"] }""", MessageCode.PathMissing)]
	[InlineData("null", MessageCode.RequestEmpty)]
	[InlineData("{ nope", MessageCode.RequestNotJson)]
	[InlineData(null, MessageCode.RequestNotJson)]
	public void A_run_that_cannot_start_is_answered_with_the_reason(string? request, MessageCode reason) =>
		Assert.Equal((int)reason, (int)NativeLibrary.CallWithText("zzmi_run", request)["error"]!["code"]!);

	[Theory]
	[InlineData("zzmi_analyze")]
	[InlineData("zzmi_mods")]
	public void Every_function_answers_a_bad_request(string function) =>
		Assert.Equal((int)MessageCode.RequestNotJson, (int)NativeLibrary.CallWithText(function, "[")["error"]!["code"]!);

	[Fact]
	public void The_mods_of_a_folder_are_listed_as_a_run_names_them()
	{
		using var mods = new OutdatedMods("one.ini", "DISABLED_two.ini");
		mods.Write("sub/three.ini", "not even an ini [[[");

		Assert.Equal(["one.ini", "sub/three.ini"], Listed(new { path = mods.Folder }));
		Assert.Equal(["DISABLED_two.ini", "one.ini", "sub/three.ini"], Listed(new { path = mods.Folder, includeDisabled = true }));
		Assert.Equal(["one.ini"], Listed(new { path = mods.PathOf("one.ini") }));
	}

	[Fact]
	public void An_analysis_can_leave_out_the_data_and_the_lint_rules()
	{
		using var mods = new OutdatedMods();
		mods.Write("mod.ini", "[TextureOverrideNoHash]\nhandling = skip\n");

		var full = Analyzed(new { path = mods.Folder, dataPath = mods.Data });
		var brief = Analyzed(new { path = mods.Folder, identify = false, lint = false });

		Assert.NotEmpty(full["diagnostics"]!.AsArray());
		Assert.NotNull(full["components"]);
		Assert.Empty(brief["diagnostics"]!.AsArray());
		Assert.Null(brief["components"]);
	}

	private static JsonNode Run(object request)
	{
		var report = NativeLibrary.Call("zzmi_run", request);
		Assert.Null(report["error"]);

		return report;
	}

	private static JsonNode Analyzed(object request) => NativeLibrary.Call("zzmi_analyze", request)["mods"]!.AsArray().Single()!;

	private static IEnumerable<string> Listed(object request) =>
		Texts(NativeLibrary.Call("zzmi_mods", request)["mods"]).Select(mod => mod.Replace('\\', '/')).Order(StringComparer.Ordinal);

	private static IEnumerable<string> Texts(JsonNode? list) => list!.AsArray().Select(text => (string)text!);
}
