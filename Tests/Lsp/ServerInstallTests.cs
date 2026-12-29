using System.Runtime.Versioning;
using System.Text;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class ServerInstallTests
{
	private const string Kept = "xxmi-lsp 0.9.0";

	[Theory]
	[InlineData(Platform.Linux)]
	[InlineData(Platform.MacOs)]
	public async Task On_linux_and_macos_the_programs_go_beside_the_users_other_programs(string os)
	{
		using var machine = new Machine(os);

		await machine.InstallRelease();

		Assert.Equal(["xxmi", "xxmi-lsp"], Names(Path.Combine(machine.Home, ".local", "bin")));
	}

	[Fact]
	public async Task On_windows_the_programs_get_a_folder_with_their_licence()
	{
		using var machine = new Machine(Platform.Windows);

		await machine.InstallRelease();

		Assert.Equal(["LICENSE", "xxmi-lsp.exe", "xxmi.exe"], Names(Path.Combine(machine.LocalAppData, "Programs", "xxmi")));
	}

	[Fact]
	[UnsupportedOSPlatform("windows")]
	public async Task The_installed_programs_may_be_started()
	{
		if (OperatingSystem.IsWindows())
			Assert.Skip("Windows has no such permission.");
		using var machine = new Machine();

		await machine.InstallRelease();

		Assert.True(File.GetUnixFileMode(machine.ServerPath).HasFlag(UnixFileMode.UserExecute));
	}

	[Fact]
	public async Task A_release_packed_inside_a_folder_installs_the_same()
	{
		using var machine = new Machine();
		var files = XxmiRelease.Files(machine.Platform).Select(file => ("xxmi-1.0.1/" + file.Name, file.Text));
		XxmiRelease.Publish(machine.Web, machine.Platform, XxmiRelease.Version, [.. files]);

		var result = await machine.Install();

		Assert.True(result.Success);
		Assert.True(File.Exists(machine.ServerPath));
		Assert.True(File.Exists(Path.Combine(result.Install!.EditorsFolder, "manifest.json")));
	}

	[Fact]
	public async Task An_update_replaces_the_server()
	{
		using var machine = new Machine();
		await machine.InstallRelease();

		await machine.InstallRelease(XxmiRelease.Newer);

		Assert.Equal(XxmiRelease.Newer, (await machine.ServerStatus()).InstalledVersion);
	}

	[Theory]
	[InlineData("xxmi-1.0.1-linux-x64.zip", "changed on the way", MessageCode.DataChecksumMismatch)]
	[InlineData("xxmi-lang-1.0.1.vsix", "changed on the way", MessageCode.DataChecksumMismatch)]
	[InlineData(FakeGitHub.Sums, "", MessageCode.DataChecksumUnpublished)]
	public async Task A_download_that_cannot_be_trusted_leaves_the_server_as_it_was(string asset, string content, MessageCode reason)
	{
		using var machine = new Machine();
		Machine.Write(machine.ServerPath, Kept);
		machine.Publish();
		machine.Web.Serve(FakeGitHub.AssetUrl(Installer.Repository, XxmiRelease.Version, asset), Encoding.UTF8.GetBytes(content));

		var result = await machine.Install();

		Assert.False(result.Success);
		Assert.Equal(reason, result.Error!.Cause!.Code);
		Assert.Equal(Kept, File.ReadAllText(machine.ServerPath));
	}

	[Fact]
	public async Task A_release_whose_editor_files_cannot_be_stored_leaves_the_server_as_it_was()
	{
		using var machine = new Machine();
		Machine.Write(machine.ServerPath, Kept);
		machine.Publish();
		machine.Folder("cache", XxmiRelease.Version, Platform.VsixName(XxmiRelease.Version));

		var result = await machine.Install();

		Assert.False(result.Success);
		Assert.Equal(Kept, File.ReadAllText(machine.ServerPath));
	}

	[Fact]
	public async Task A_server_that_cannot_be_replaced_is_reported_and_nothing_is_left_beside_it()
	{
		using var machine = new Machine();
		machine.Publish();
		Machine.Write(Path.Combine(machine.ServerPath, "in the way"), "");

		var result = await machine.Install();

		Assert.False(result.Success);
		Assert.Equal(MessageCode.LspReplaceFailed, result.Error!.Code);
		Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(machine.ServerPath)!, "*.tmp"));
	}

	[Fact]
	public async Task A_release_cannot_write_outside_its_folder()
	{
		using var machine = new Machine();
		XxmiRelease.Publish(
			machine.Web, machine.Platform, XxmiRelease.Version, [.. XxmiRelease.Files(machine.Platform), ("editors/../../../escaped.txt", "")]);

		var result = await machine.Install();

		Assert.False(result.Success);
		Assert.Empty(Directory.GetFiles(machine.Folder(), "escaped.txt", SearchOption.AllDirectories));
	}

	[Fact]
	public async Task A_release_name_that_is_no_version_is_refused()
	{
		using var machine = new Machine();
		machine.Publish("1.0/../../..");

		var result = await machine.Install();

		Assert.False(result.Success);
		Assert.Equal(MessageCode.LspUnusableTag, result.Error!.Code);
	}

	[Fact]
	public async Task A_processor_without_a_build_is_named()
	{
		using var machine = new Machine(arch: "arm");
		machine.Web.Publish(Installer.Repository, XxmiRelease.Version);

		var result = await machine.Install();

		Assert.False(result.Success);
		Assert.Equal(Message.Of(MessageCode.LspNoProcessorBuild, "arm"), result.Error);
	}

	[Fact]
	public async Task Without_a_connection_the_install_says_so()
	{
		using var machine = new Machine();
		machine.Web.IsDown = true;

		var result = await machine.Install();

		Assert.False(result.Success);
		Assert.NotNull(result.Error);
	}

	[Theory]
	[InlineData(Platform.Linux, MessageCode.LspPathNotSet)]
	[InlineData(Platform.Windows, MessageCode.LspPathAdded)]
	public async Task The_user_learns_about_the_path_when_the_folder_was_not_on_it(string os, MessageCode expected)
	{
		using var machine = new Machine(os);
		machine.Publish();

		var result = await machine.Install();

		Assert.Equal(expected, Assert.Single(result.Warnings).Code);
	}

	[Fact]
	public async Task An_install_asks_github_for_the_latest_release_and_its_files_once()
	{
		using var machine = new Machine();
		machine.Publish();

		await machine.Install();

		Assert.Equal(2, machine.Web.Asked.Count(url => url.StartsWith("https://api.github.com/", StringComparison.Ordinal)));
	}

	[Fact]
	public async Task A_cancelled_install_stops_and_changes_nothing()
	{
		using var machine = new Machine();
		using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		machine.Publish();
		machine.Web.BeforeAnswer = cancel.CancelAsync;

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => machine.Installer.Install(cancel.Token));

		Assert.False(File.Exists(machine.ServerPath));
	}

	private static IEnumerable<string> Names(string folder) =>
		Directory.GetFileSystemEntries(folder).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal);
}
