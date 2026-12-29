using System.Text.Json;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class NotepadPlusTests
{
	private const string Dark = """<NotepadPlus><GUIConfigs><GUIConfig name="DarkMode" enable="yes" /></GUIConfigs></NotepadPlus>""";

	[Theory]
	[InlineData(false, "Migoto.udl.xml", "[lspservers.migoto]")]
	[InlineData(true, "Migoto (dark theme).udl.xml", "[lspservers.\"migoto (dark)\"]")]
	public async Task The_set_up_adds_the_language_that_suits_the_theme_and_its_server(bool dark, string language, string table)
	{
		using var machine = await WithNotepad();
		if (dark)
			Machine.Write(Path.Combine(Settings(machine), "config.xml"), Dark);

		var result = await machine.Apply("notepadpp");

		Assert.True(result.Success);
		Assert.Equal([language], Languages(machine));
		Assert.Equal(
			[table, "mode = \"io\"", $"executable = '{machine.ServerPath}'", "auto_start_server = true"],
			File.ReadAllLines(Config(machine)).Where(line => line.Length > 0));
		Assert.True((await machine.Status("notepadpp")).IsSetUp);
	}

	[Fact]
	public async Task A_change_of_the_theme_keeps_the_language_the_user_has()
	{
		using var machine = await WithNotepad();
		await machine.Apply("notepadpp");
		Machine.Write(Path.Combine(Settings(machine), "config.xml"), Dark);

		await machine.Apply("notepadpp");

		Assert.Equal(["Migoto.udl.xml"], Languages(machine));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Of_two_languages_the_other_one_goes_only_when_the_app_put_it_there(bool ours)
	{
		using var machine = await WithNotepad();
		var languages = Path.Combine(Settings(machine), "userDefineLangs");
		Machine.Write(Path.Combine(languages, "Migoto.udl.xml"), "<old/>");
		Machine.Write(Path.Combine(languages, "Migoto (dark theme).udl.xml"), "<mine/>");
		if (ours)
			File.WriteAllBytes(Path.Combine(languages, "Migoto (dark theme).udl.xml"), machine.Syntax.NotepadDark.Content);

		await machine.Apply("notepadpp");

		Assert.Equal(!ours, Languages(machine).Contains("Migoto (dark theme).udl.xml"));
	}

	[Fact]
	public async Task The_users_servers_and_comments_are_kept()
	{
		using var machine = await WithNotepad();
		const string Before = "# my servers\n[lspservers.python]\nmode = \"io\" # keep\n\n";
		const string After = "\n[lspservers.rust]\nexecutable = 'ra'\n";
		Machine.Write(Config(machine), Before + "[lspservers.migoto] # old\nmode = \"tcp\"\nport = 1\n" + After);

		await machine.Apply("notepadpp");

		var text = File.ReadAllText(Config(machine));
		Assert.StartsWith(Before, text);
		Assert.EndsWith(After, text);
		Assert.DoesNotContain("tcp", text);
		Assert.Equal(1, text.Split("[lspservers.migoto]").Length - 1);
		Assert.True((await machine.Status("notepadpp")).IsSetUp);
	}

	[Fact]
	public async Task The_server_of_the_other_theme_is_removed()
	{
		using var machine = await WithNotepad();
		Machine.Write(Config(machine), "[lspservers.\"migoto (dark)\"]\nmode = \"io\"\n");
		await machine.Apply("notepadpp");

		Assert.DoesNotContain("dark", File.ReadAllText(Config(machine)));
	}

	[Fact]
	public async Task A_server_entry_for_another_program_is_outdated()
	{
		using var machine = await WithNotepad();
		await machine.Apply("notepadpp");
		File.WriteAllText(Config(machine), File.ReadAllText(Config(machine)).Replace(machine.ServerPath, @"C:\old\xxmi-lsp.exe"));

		Assert.Equal(PieceKind.Outdated, (await machine.Status("notepadpp")).Client.Kind);
	}

	[Fact]
	public async Task Without_the_plugin_the_user_is_told_to_install_it()
	{
		using var machine = await WithNotepad(plugin: false);

		var result = await machine.Apply("notepadpp");

		Assert.Contains(result.Notes!, note => note.Code == MessageCode.LspNppPlugin);
		Assert.Equal(PieceKind.Missing, (await machine.Status("notepadpp")).Client.Kind);
	}

	[Fact]
	public async Task A_highlighting_download_that_was_changed_is_refused()
	{
		using var machine = await WithNotepad();
		machine.Web.Serve(machine.Syntax.NotepadLight.Url, [1, 2, 3]);

		var result = await machine.Apply("notepadpp");

		Assert.False(result.Success);
		Assert.Empty(Directory.GetFiles(machine.AppData, "*.udl.xml", SearchOption.AllDirectories));
	}

	[Fact]
	public async Task A_user_name_with_an_apostrophe_gives_a_path_notepad_can_read()
	{
		using var machine = await WithNotepad(user: "O'Brien");

		await machine.Apply("notepadpp");

		var line = File.ReadAllLines(Config(machine)).Single(line => line.StartsWith("executable = ", StringComparison.Ordinal));
		Assert.Equal(machine.ServerPath, JsonSerializer.Deserialize<string>(line["executable = ".Length..]));
	}

	[Fact]
	public async Task A_portable_install_is_set_up_in_its_own_folder()
	{
		using var machine = await WithNotepad();
		Machine.Write(Path.Combine(Install(machine), "doLocalConf.xml"), "");

		await machine.Apply("notepadpp");

		Assert.True(File.Exists(Path.Combine(Install(machine), "userDefineLangs", "Migoto.udl.xml")));
		Assert.False(Directory.Exists(Settings(machine)));
	}

	[Fact]
	public async Task A_second_set_up_changes_nothing()
	{
		using var machine = await WithNotepad();
		await machine.Apply("notepadpp");
		var before = FileTree.Of(machine.AppData);

		await machine.Apply("notepadpp");

		Assert.Equal(before, FileTree.Of(machine.AppData));
	}

	private static async Task<Machine> WithNotepad(bool plugin = true, string user = "local")
	{
		var machine = new Machine(Platform.Windows, user: user);
		machine.Variables["ProgramFiles"] = machine.Folder("programs");
		machine.AddProgram(Path.Combine(Install(machine), "notepad++.exe"));
		if (plugin)
			Machine.Write(Path.Combine(Install(machine), "plugins", "NppLspClient", "NppLspClient.dll"), "");
		await machine.InstallRelease();

		return machine;
	}

	private static string Install(Machine machine) => Path.Combine(machine.Folder("programs"), "Notepad++");

	private static string Settings(Machine machine) => Path.Combine(machine.AppData, "Notepad++");

	private static string Config(Machine machine) =>
		Path.Combine(Settings(machine), "plugins", "Config", "NppLspClient", "NppLspClientConfig.toml");

	private static IEnumerable<string> Languages(Machine machine) =>
		Directory.GetFiles(Path.Combine(Settings(machine), "userDefineLangs")).Select(path => Path.GetFileName(path));
}
