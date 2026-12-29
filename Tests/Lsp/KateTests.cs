using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class KateTests
{
	private const string Syntax = "org.kde.syntax-highlighting/syntax";

	[Theory]
	[InlineData(Platform.Linux, "home/.config/kate", "home/.local/share")]
	[InlineData(Platform.MacOs, "home/Library/Application Support/kate", "home/Library/Application Support")]
	[InlineData(Platform.Windows, "local/kate", "local")]
	public async Task The_set_up_adds_the_server_and_the_highlighting(string os, string settings, string data)
	{
		using var machine = await WithKate(os);

		var result = await machine.Apply("kate");

		Assert.True(result.Success);
		Assert.Equal([MessageCode.LspRestartEditor], result.Notes!.Select(note => note.Code));
		Assert.NotNull(Servers(Path.Combine(machine.Folder(), settings))["migoto"]);
		AssertHighlighting(Path.Combine(machine.Folder(), data));
		Assert.True((await machine.Status("kate")).IsSetUp);
	}

	[Theory]
	[InlineData(Platform.Linux, "home/.config/kate", true)]
	[InlineData(Platform.Windows, "local/kate", false)]
	public async Task Kate_is_told_where_the_server_is(string os, string settings, bool fullPath)
	{
		using var machine = await WithKate(os);

		await machine.Apply("kate");

		var command = Servers(Path.Combine(machine.Folder(), settings))["migoto"]!["command"]!.AsArray().Select(part => (string)part!);
		Assert.Equal([fullPath ? machine.ServerPath : "xxmi-lsp", "--stdio"], command);
	}

	[Fact]
	public async Task The_users_servers_and_settings_are_kept()
	{
		using var machine = await WithKate();
		var file = Settings(machine);
		const string Own = """
			{
			  // my servers
			  "servers": { "rust": { "command": ["rust-analyzer"] } },
			  "global": { "x": true },
			}
			""";
		Machine.Write(file, Own);

		var result = await machine.Apply("kate");

		Assert.True(result.Success);
		var settings = JsonNode.Parse(File.ReadAllText(file))!;
		Assert.Equal("rust-analyzer", (string)settings["servers"]!["rust"]!["command"]![0]!);
		Assert.NotNull(settings["servers"]!["migoto"]);
		Assert.True((bool)settings["global"]!["x"]!);
		Assert.Equal(Own, File.ReadAllText(file + ".back"));
	}

	[Theory]
	[InlineData("{ broken")]
	[InlineData("[]")]
	public async Task Settings_that_cannot_be_read_are_left_as_they_are(string own)
	{
		using var machine = await WithKate();
		Machine.Write(Settings(machine), own);

		var result = await machine.Apply("kate");

		Assert.False(result.Success);
		Assert.Equal(own, File.ReadAllText(Settings(machine)));
		Assert.False(Directory.Exists(Path.Combine(machine.Home, ".local", "share")));
	}

	[Fact]
	public async Task The_first_copy_of_the_users_settings_outlives_a_second_set_up()
	{
		const string Own = """{ "servers": {} }""";
		using var machine = await WithKate();
		Machine.Write(Settings(machine), Own);
		await machine.Apply("kate");
		File.WriteAllText(Settings(machine), """{ "servers": { "rust": {} } }""");

		await machine.Apply("kate");

		Assert.Equal(Own, File.ReadAllText(Settings(machine) + ".back"));
	}

	[Fact]
	public async Task Settings_the_user_deleted_show_as_not_set_up()
	{
		using var machine = await WithKate();
		await machine.Apply("kate");
		File.Delete(Settings(machine));

		Assert.Equal(PieceKind.Missing, (await machine.Status("kate")).Client.Kind);
	}

	[Fact]
	public async Task A_second_set_up_changes_nothing()
	{
		using var machine = await WithKate();
		Machine.Write(Settings(machine), """{ "servers": {} }""");
		await machine.Apply("kate");
		var before = FileTree.Of(machine.Home);

		await machine.Apply("kate");

		Assert.Equal(before, FileTree.Of(machine.Home));
	}

	[Fact]
	public async Task The_flatpak_version_gets_files_of_its_own()
	{
		using var machine = new Machine();
		await machine.InstallRelease();
		var flatpak = machine.Folder("home", ".var", "app", "org.kde.kate");
		Directory.CreateDirectory(Path.Combine(flatpak, "config", "kate"));

		var result = await machine.Apply("kate");

		Assert.True(result.Success);
		Assert.NotNull(Servers(Path.Combine(flatpak, "config", "kate"))["migoto"]);
		AssertHighlighting(Path.Combine(flatpak, "data"));
		Assert.False(Directory.Exists(Path.Combine(machine.Home, ".config")));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task The_data_folder_of_the_system_is_used_when_it_is_a_full_path(bool full)
	{
		using var machine = await WithKate();
		var data = machine.Folder("data");
		machine.Variables["XDG_DATA_HOME"] = full ? data : "relative";

		await machine.Apply("kate");

		AssertHighlighting(full ? data : Path.Combine(machine.Home, ".local", "share"));
	}

	[Fact]
	public async Task The_same_data_folder_written_two_ways_is_filled_once()
	{
		using var machine = await WithKate();
		machine.Variables["XDG_DATA_HOME"] = Path.Combine(machine.Folder("home", ".var", "app", "org.kde.kate"), "config", "..", "data");

		var result = await machine.Apply("kate");

		Assert.Single(result.Changed, path => path.EndsWith("pcre2.xml", StringComparison.Ordinal));
	}

	public static TheoryData<string> DamagedArchives => ["changed", "missing", "climbing", "no zip"];

	[Theory]
	[MemberData(nameof(DamagedArchives))]
	public async Task A_damaged_highlighting_archive_is_a_warning_and_writes_no_file(string damage)
	{
		var archive = damage switch
		{
			"changed" => Zip.Of(("k/migoto.xml", SyntaxFiles.Xxmi), ("k/pcre2.xml", "changed")),
			"missing" => Zip.Of(("k/migoto.xml", SyntaxFiles.Xxmi)),
			"climbing" => Zip.Of(("../migoto.xml", SyntaxFiles.Xxmi), ("../pcre2.xml", SyntaxFiles.Pcre2)),
			_ => [1, 2, 3],
		};
		using var machine = await WithKate(syntax: new SyntaxFiles { Kate = new SyntaxFile("kate.zip", archive) });

		var result = await machine.Apply("kate");

		Assert.True(result.Success);
		Assert.Equal(MessageCode.LspHighlightingFailed, Assert.Single(result.Warnings).Code);
		Assert.False(Directory.Exists(Path.Combine(machine.Home, ".local", "share")));
	}

	[Fact]
	public async Task A_highlighting_download_that_was_changed_is_refused()
	{
		using var machine = await WithKate();
		machine.Web.Serve(machine.Syntax.Kate.Url, Zip.Of(("k/migoto.xml", "other")));

		var result = await machine.Apply("kate");

		Assert.Equal(MessageCode.LspHighlightingFailed, Assert.Single(result.Warnings).Code);
	}

	[Theory]
	[InlineData(false, 0)]
	[InlineData(true, 1)]
	public async Task The_highlighting_is_downloaded_once_unless_the_copy_was_damaged(bool damaged, int downloads)
	{
		using var machine = await WithKate();
		await machine.Apply("kate");
		var copy = Directory.GetFiles(machine.Folder("cache"), machine.Syntax.Kate.Name, SearchOption.AllDirectories).Single();
		if (damaged)
			File.WriteAllText(copy, "damaged");
		var before = machine.Web.Asked.Count;

		var result = await machine.Apply("kate");

		Assert.Empty(result.Warnings);
		Assert.Equal(downloads, machine.Web.Asked.Count - before);
	}

	[Theory]
	[InlineData(null, PieceKind.Missing)]
	[InlineData("<old/>", PieceKind.Outdated)]
	public async Task Highlighting_that_is_gone_or_old_shows(string? content, PieceKind expected)
	{
		using var machine = await WithKate();
		await machine.Apply("kate");
		foreach (var file in Directory.GetFiles(Path.Combine(machine.Home, ".local", "share", Syntax)))
		{
			File.Delete(file);
			if (content is not null)
				File.WriteAllText(file, content);
		}

		var status = await machine.Status("kate");
		Assert.Equal(expected, status.Highlighting.Kind);
		Assert.False(status.IsSetUp);
	}

	private static async Task<Machine> WithKate(string os = Platform.Linux, SyntaxFiles? syntax = null)
	{
		var machine = new Machine(os, syntax: syntax);
		machine.AddToPath("kate");
		await machine.InstallRelease();

		return machine;
	}

	private static string Settings(Machine machine) => Path.Combine(machine.Home, ".config", "kate", "lspclient", "settings.json");

	private static JsonNode Servers(string kate) =>
		JsonNode.Parse(File.ReadAllText(Path.Combine(kate, "lspclient", "settings.json")))!["servers"]!;

	private static void AssertHighlighting(string data)
	{
		Assert.Equal(SyntaxFiles.Xxmi, File.ReadAllText(Path.Combine(data, Syntax, "migoto.xml")));
		Assert.Equal(SyntaxFiles.Pcre2, File.ReadAllText(Path.Combine(data, Syntax, "pcre2.xml")));
	}
}
