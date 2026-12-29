using System.Text;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class EditorFilesTests
{
	private const string Url = "https://files.example/xxmi.lua";
	private const string Content = "return { web = true }";
	private static readonly string Sum = new SyntaxFile("xxmi.lua", Encoding.UTF8.GetBytes(Content)).Sha256;

	public static TheoryData<string, MessageCode> RefusedFiles => new()
	{
		{ $$"""{ "url": "{{Url}}", "target": "xxmi.lua" }""", MessageCode.LspManifestFileInvalid },
		{ $$"""{ "url": "{{Url}}", "sha256": "{{new string('0', 64)}}", "target": "xxmi.lua" }""", MessageCode.LspChecksumMismatch },
		{ $$"""{ "url": "{{Url.Replace("https", "http")}}", "sha256": "{{Sum}}", "target": "xxmi.lua" }""", MessageCode.LspNotHttps },
		{ """{ "source": "editors/neovim/lsp/xxmi.lua", "target": "xxmi.lua", "mode": "append" }""", MessageCode.LspManifestMode },
		{ """{ "source": "editors/neovim/lsp/xxmi.lua" }""", MessageCode.LspManifestFieldMissing },
	};

	[Theory]
	[MemberData(nameof(RefusedFiles))]
	public async Task A_file_that_cannot_be_trusted_is_refused_and_the_users_own_stays(string file, MessageCode reason)
	{
		using var machine = await WithManifest(Manifest(file));
		Machine.Write(Installed(machine), "-- mine");

		var result = await machine.Apply("neovim");

		Assert.False(result.Success);
		Assert.Equal(reason, result.Error!.Cause!.Code);
		Assert.Equal("-- mine", File.ReadAllText(Installed(machine)));
	}

	[Fact]
	public async Task A_file_cannot_be_written_outside_the_editors_folder()
	{
		using var machine = await WithManifest(Manifest("""{ "source": "editors/neovim/lsp/xxmi.lua", "target": "../../escaped.lua" }"""));

		var result = await machine.Apply("neovim");

		Assert.False(result.Success);
		Assert.Empty(Directory.GetFiles(machine.Folder(), "escaped.lua", SearchOption.AllDirectories));
	}

	[Fact]
	public async Task A_manifest_made_for_a_newer_app_is_refused()
	{
		using var machine = await WithManifest(
			Manifest("""{ "source": "editors/neovim/lsp/xxmi.lua", "target": "xxmi.lua" }""", version: 2));

		var result = await machine.Apply("neovim");

		Assert.Equal(MessageCode.LspManifestVersion, result.Error!.Cause!.Code);
		Assert.False(File.Exists(Installed(machine)));
	}

	[Fact]
	public async Task A_downloaded_file_is_accepted_with_its_checksum_in_capitals()
	{
		using var machine = await WithManifest(
			Manifest($$"""{ "url": "{{Url}}", "sha256": "{{Sum.ToUpperInvariant()}}", "target": "xxmi.lua" }"""));

		var result = await machine.Apply("neovim");

		Assert.True(result.Success, result.Error?.ToString());
		Assert.Equal(Content, File.ReadAllText(Installed(machine)));
	}

	[Fact]
	public async Task An_update_that_brings_another_file_asks_for_a_set_up_again()
	{
		using var machine = await WithManifest(Manifest("""{ "source": "editors/neovim/lsp/xxmi.lua", "target": "xxmi.lua" }"""));
		await machine.Apply("neovim");
		MakeOlder(machine);

		await Release(machine, XxmiRelease.Newer, Manifest("""{ "source": "editors/neovim/lsp/xxmi.lua", "target": "other.lua" }"""));

		Assert.Equal(PieceKind.Missing, (await machine.Status("neovim")).Client.Kind);
	}

	private static async Task<Machine> WithManifest(string manifest)
	{
		var machine = new Machine();
		machine.AddToPath("nvim");
		machine.Web.Serve(Url, Encoding.UTF8.GetBytes(Content));
		machine.Web.Serve(Url.Replace("https", "http"), Encoding.UTF8.GetBytes(Content));
		await Release(machine, XxmiRelease.Version, manifest);

		return machine;
	}

	private static async Task Release(Machine machine, string version, string manifest)
	{
		var files = XxmiRelease.Files(machine.Platform, version).Where(file => file.Name != "editors/manifest.json");
		XxmiRelease.Publish(machine.Web, machine.Platform, version, [.. files, ("editors/manifest.json", manifest)]);
		await machine.Installer.LatestVersion(TestContext.Current.CancellationToken);

		Assert.True((await machine.Install()).Success);
	}

	private static string Manifest(string file, int version = 1) => $$"""
		{
		  "manifestVersion": {{version}},
		  "roots": { "neovim": { "linux": "~/.config/nvim" } },
		  "files": [ { "editor": "neovim", "root": "neovim", {{file[1..]}} ]
		}
		""";

	private static string Installed(Machine machine) => Path.Combine(machine.Home, ".config", "nvim", "xxmi.lua");

	private static void MakeOlder(Machine machine)
	{
		foreach (var manifest in Directory.GetFiles(machine.Folder("cache"), "manifest.json", SearchOption.AllDirectories))
			File.SetLastWriteTimeUtc(manifest, DateTime.UtcNow.AddDays(-1));
	}
}
