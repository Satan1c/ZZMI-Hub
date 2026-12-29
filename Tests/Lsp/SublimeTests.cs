using System.Text.Json;
using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class SublimeTests
{
	private static readonly JsonDocumentOptions Comments = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

	[Theory]
	[InlineData(Platform.Linux, "home/.config/sublime-text")]
	[InlineData(Platform.MacOs, "home/Library/Application Support/Sublime Text")]
	[InlineData(Platform.Windows, "roaming/Sublime Text")]
	public async Task The_set_up_adds_the_server_and_the_highlighting(string os, string folder)
	{
		using var machine = await WithSublime(os);
		var sublime = Path.Combine(machine.Folder(), folder);
		Directory.CreateDirectory(Path.Combine(sublime, "Packages", "LSP"));

		var result = await machine.Apply("sublime");

		Assert.True(result.Success);
		AssertSetUp(machine, sublime);
		Assert.Equal(SyntaxFiles.Snippet, File.ReadAllText(Path.Combine(sublime, "Packages", "Migoto", "Snippets", "if.sublime-snippet")));
		Assert.False(File.Exists(Path.Combine(sublime, "Packages", "Migoto", "other.txt")));
		Assert.True((await machine.Status("sublime")).IsSetUp);
	}

	[Fact]
	public async Task Without_the_appdata_variable_the_usual_windows_folder_is_used()
	{
		using var machine = await WithSublime(Platform.Windows);
		machine.Variables.Remove("APPDATA");

		await machine.Apply("sublime");

		AssertSetUp(machine, Path.Combine(machine.Home, "AppData", "Roaming", "Sublime Text"));
	}

	[Fact]
	public async Task A_portable_install_is_set_up_in_its_own_folder()
	{
		using var machine = new Machine();
		var folder = machine.Folder("portable");
		machine.AddProgram(Path.Combine(folder, "sublime_text"));
		await machine.ChooseFolder("sublime", folder);
		await machine.InstallRelease();
		var data = machine.Folder("portable", "Data");

		await machine.Apply("sublime");

		AssertSetUp(machine, data);
		Assert.False(Directory.Exists(Sublime(machine)));
	}

	[Fact]
	public async Task The_users_settings_keep_their_comments_and_order()
	{
		using var machine = await WithSublime();
		const string Rest = """
				"pyright": { "enabled": true }, /* on */
				"clangd": { "command": ["clangd"], },
			}

			""";
		const string Own = "{\n\t// mine\n" + Rest;
		Machine.Write(LanguageServers(machine), Own);

		await machine.Apply("sublime");

		var text = File.ReadAllText(LanguageServers(machine));
		Assert.StartsWith("{\n\t// mine\n", text);
		Assert.EndsWith(Rest, text);
		Assert.NotNull(Json(LanguageServers(machine))["xxmi-lsp"]);
		Assert.Equal(Own, File.ReadAllText(LanguageServers(machine) + ".back"));
	}

	[Fact]
	public async Task The_users_packages_stay_listed_and_lsp_is_added_once()
	{
		using var machine = await WithSublime();
		Machine.Write(PackageControl(machine), """{ "installed_packages": ["Emmet"], "bootstrapped": true }""");

		await machine.Apply("sublime");
		await machine.Apply("sublime");

		var settings = Json(PackageControl(machine));
		Assert.Equal(["Emmet", "LSP"], settings["installed_packages"]!.AsArray().Select(name => (string)name!));
		Assert.True((bool)settings["bootstrapped"]!);
	}

	[Fact]
	public async Task Letters_of_other_alphabets_and_windows_line_ends_survive()
	{
		using var machine = await WithSublime();
		const string Own = "{\r\n\t// мої сервери\r\n\t\"pyright\": {},\r\n\t\"xxmi-lsp\": { \"command\": [] }\r\n}\r\n";
		Machine.Write(LanguageServers(machine), Own);

		await machine.Apply("sublime");

		var text = File.ReadAllText(LanguageServers(machine));
		Assert.StartsWith(Own[..Own.IndexOf("{ \"command", StringComparison.Ordinal)], text);
		Assert.Equal(machine.ServerPath, (string)Json(LanguageServers(machine))["xxmi-lsp"]!["command"]![0]!);
		Assert.DoesNotContain('\n', text.Replace("\r\n", ""));
	}

	[Fact]
	public async Task A_package_list_that_is_no_list_is_left_alone()
	{
		const string Own = """{ "installed_packages": "Emmet" }""";
		using var machine = await WithSublime();
		Machine.Write(PackageControl(machine), Own);

		var result = await machine.Apply("sublime");

		Assert.NotEmpty(Problems(result));
		Assert.Equal(Own, File.ReadAllText(PackageControl(machine)));
	}

	[Fact]
	public async Task A_server_entry_for_another_program_is_outdated_and_corrected()
	{
		using var machine = await WithSublime();
		Directory.CreateDirectory(Path.Combine(Sublime(machine), "Packages", "LSP"));
		await machine.Apply("sublime");
		Machine.Write(LanguageServers(machine), """{ "xxmi-lsp": { "command": ["/old/xxmi-lsp"] }, "other": {} }""");
		var before = await machine.Status("sublime");

		await machine.Apply("sublime");

		Assert.Equal(PieceKind.Outdated, before.Client.Kind);
		Assert.True((await machine.Status("sublime")).IsSetUp);
		Assert.NotNull(Json(LanguageServers(machine))["other"]);
	}

	[Theory]
	[InlineData("LanguageServers")]
	[InlineData("Package Control")]
	public async Task Settings_that_cannot_be_read_are_reported_and_neither_file_changes(string damaged)
	{
		const string Own = "{ \"mine\": ";
		using var machine = await WithSublime();
		var user = Path.Combine(Sublime(machine), "Packages", "User");
		Machine.Write(Path.Combine(user, damaged + ".sublime-settings"), Own);

		var result = await machine.Apply("sublime");

		Assert.Contains(
			Problems(result), problem => problem is { Code: MessageCode.LspConfigRefused } or { Cause.Code: MessageCode.LspConfigRefused });
		Assert.Equal([Path.Combine(user, damaged + ".sublime-settings")], Directory.GetFiles(user));
		Assert.Equal(Own, File.ReadAllText(Path.Combine(user, damaged + ".sublime-settings")));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task The_user_learns_when_package_control_has_to_be_installed_first(bool present)
	{
		using var machine = await WithSublime();
		if (present)
			Machine.Write(Path.Combine(Sublime(machine), "Installed Packages", "Package Control.sublime-package"), "");

		var result = await machine.Apply("sublime");

		Assert.Equal(!present, result.Notes!.Any(note => note.Code == MessageCode.LspSublimePackageControl));
	}

	[Fact]
	public async Task Without_the_lsp_package_sublime_is_not_set_up_yet()
	{
		using var machine = await WithSublime();

		await machine.Apply("sublime");

		Assert.Equal(PieceKind.Missing, (await machine.Status("sublime")).Client.Kind);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task A_zipped_package_is_removed_only_when_the_app_put_it_there(bool ours)
	{
		using var machine = await WithSublime();
		var zipped = Path.Combine(machine.Folder("home", ".config", "sublime-text", "Installed Packages"), "Migoto.sublime-package");
		File.WriteAllBytes(zipped, ours ? machine.Syntax.Sublime.Content : [1, 2, 3]);

		await machine.Apply("sublime");

		Assert.Equal(!ours, File.Exists(zipped));
	}

	[Fact]
	public async Task A_package_cannot_write_outside_its_folder()
	{
		var climbing = Zip.Of(("sublime-text-pkg/Migoto.sublime-syntax", SyntaxFiles.SublimeSyntax), ("sublime-text-pkg/../../escaped.txt", ""));
		using var machine = await WithSublime(syntax: new SyntaxFiles { Sublime = new SyntaxFile("Migoto.sublime-package", climbing) });

		var result = await machine.Apply("sublime");

		Assert.NotEmpty(Problems(result));
		Assert.Empty(Directory.GetFiles(machine.Folder(), "escaped.txt", SearchOption.AllDirectories));
		Assert.False(Directory.Exists(Path.Combine(Sublime(machine), "Packages", "Migoto")));
	}

	[Fact]
	public async Task A_second_set_up_changes_nothing()
	{
		using var machine = await WithSublime();
		Machine.Write(LanguageServers(machine), "{ }");
		await machine.Apply("sublime");
		var before = FileTree.Of(machine.Home);

		await machine.Apply("sublime");

		Assert.Equal(before, FileTree.Of(machine.Home));
	}

	private static async Task<Machine> WithSublime(string os = Platform.Linux, SyntaxFiles? syntax = null)
	{
		var machine = new Machine(os, syntax: syntax);
		machine.AddToPath("subl");
		await machine.InstallRelease();

		return machine;
	}

	private static void AssertSetUp(Machine machine, string sublime)
	{
		var packages = Path.Combine(sublime, "Packages");
		var server = Json(Path.Combine(packages, "User", "LanguageServers.sublime-settings"))["xxmi-lsp"]!;

		Assert.Equal([machine.ServerPath], server["command"]!.AsArray().Select(part => (string)part!));
		Assert.Equal((true, "source.migoto"), ((bool)server["enabled"]!, (string)server["selector"]!));
		Assert.Equal(SyntaxFiles.SublimeSyntax, File.ReadAllText(Path.Combine(packages, "Migoto", "Migoto.sublime-syntax")));
	}

	private static IEnumerable<Message> Problems(EditorSetupResult result) =>
		result.Error is { } error ? [.. result.Warnings, error] : result.Warnings;

	private static string Sublime(Machine machine) => Path.Combine(machine.Home, ".config", "sublime-text");

	private static string LanguageServers(Machine machine) =>
		Path.Combine(Sublime(machine), "Packages", "User", "LanguageServers.sublime-settings");

	private static string PackageControl(Machine machine) =>
		Path.Combine(Sublime(machine), "Packages", "User", "Package Control.sublime-settings");

	private static JsonNode Json(string file) => JsonNode.Parse(File.ReadAllText(file), documentOptions: Comments)!;
}
