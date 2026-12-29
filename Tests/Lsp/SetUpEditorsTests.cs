using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Setup;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class SetUpEditorsTests
{
	[Fact]
	public async Task Setting_up_the_first_editor_installs_the_server_too()
	{
		using var machine = new Machine();
		machine.AddToPath("nvim");
		machine.Publish();

		var outcome = await machine.SetUp("neovim");

		Assert.True(outcome.Success);
		Assert.True(outcome.Downloaded);
		Assert.True(File.Exists(machine.ServerPath));
		Assert.True((await machine.Status("neovim")).IsSetUp);
	}

	[Fact]
	public async Task An_editor_that_is_set_up_is_left_alone_and_nothing_is_downloaded()
	{
		using var machine = new Machine();
		machine.AddToPath("nvim");
		machine.Publish();
		await machine.SetUp("neovim");
		var requests = machine.Web.Asked.Count;

		var again = await machine.SetUp("neovim");

		Assert.True(again.Success);
		Assert.Equal([MessageCode.LspEditorAlreadySetUp], Codes(again));
		Assert.Equal(requests, machine.Web.Asked.Count);
	}

	[Fact]
	public async Task Only_the_editors_that_need_it_are_set_up()
	{
		using var machine = new Machine();
		machine.AddToPath("nvim");
		machine.AddToPath("subl");
		machine.Folder("home", ".config", "sublime-text", "Packages", "LSP");
		machine.Publish();
		await machine.SetUp("neovim");

		var outcome = await machine.SetUp("neovim", "sublime");

		Assert.Contains(MessageCode.LspEditorAlreadySetUp, Codes(outcome));
		Assert.True((await machine.Status("sublime")).IsSetUp);
	}

	[Fact]
	public async Task An_editor_with_the_extension_of_an_older_release_is_updated()
	{
		using var machine = new Machine();
		var code = machine.AddVsCode();
		machine.Publish();
		await machine.SetUp("vscode");
		await machine.InstallRelease(XxmiRelease.Newer);
		var before = await machine.Status("vscode");

		await machine.SetUp("vscode");

		Assert.Equal(new PieceState(PieceKind.Outdated, XxmiRelease.Version, XxmiRelease.Newer), before.Client);
		Assert.Equal(XxmiRelease.Newer, code.Version("xxmi-lang.xxmi-lang"));
	}

	[Fact]
	public async Task A_server_the_user_installed_another_way_is_kept()
	{
		const string Own = "xxmi-lsp 1.0.1 built by hand";
		using var machine = new Machine();
		machine.AddToPath("nvim");
		machine.Publish();
		Machine.Write(machine.ServerPath, Own);

		var outcome = await machine.SetUp("neovim");

		Assert.True(outcome.Success);
		Assert.False(outcome.Downloaded);
		Assert.Equal(Own, File.ReadAllText(machine.ServerPath));
		Assert.True((await machine.Status("neovim")).IsSetUp);
	}

	[Fact]
	public async Task A_failed_first_install_leaves_the_editors_alone()
	{
		using var machine = new Machine();
		var code = machine.AddVsCode();
		machine.Web.IsDown = true;

		var outcome = await machine.SetUp("vscode");

		Assert.False(outcome.Success);
		Assert.Contains(outcome.Lines, line => line.Level == LspLevel.Error);
		Assert.Null(code.Version("xxmi-lang.xxmi-lang"));
	}

	[Theory]
	[InlineData("xxmi-lsp 1.0.1")]
	[InlineData("xxmi-lsp 7.7.7")]
	public async Task Editor_files_that_cannot_be_fetched_again_stop_the_set_up(string server)
	{
		using var machine = new Machine();
		var code = machine.AddVsCode();
		Machine.Write(machine.ServerPath, server);
		machine.Publish("2.0.0");

		var outcome = await machine.SetUp("vscode");

		Assert.False(outcome.Success);
		Assert.Equal([MessageCode.LspRestoreFailed], Codes(outcome));
		Assert.Null(code.Version("xxmi-lang.xxmi-lang"));
		Assert.Equal(server, File.ReadAllText(machine.ServerPath));
	}

	[Fact]
	public async Task An_editor_that_fails_does_not_stop_the_next_one()
	{
		using var machine = new Machine();
		machine.AddVsCode().Refused = "xxmi-lang";
		machine.AddToPath("nvim");
		machine.Publish();

		var outcome = await machine.SetUp("vscode", "neovim");

		Assert.False(outcome.Success);
		Assert.Contains(outcome.Lines, line => line is { Level: LspLevel.Error, Message.Code: MessageCode.LspEditorFailed });
		Assert.True((await machine.Status("neovim")).IsSetUp);
	}

	[Fact]
	public async Task What_went_wrong_beside_a_working_set_up_is_told()
	{
		using var machine = new Machine();
		machine.AddToPath("kate");
		machine.Publish();
		machine.Web.Serve(machine.Syntax.Kate.Url, [1, 2, 3]);

		var outcome = await machine.SetUp("kate");

		Assert.True(outcome.Success);
		Assert.Contains(outcome.Lines, line => line is { Level: LspLevel.Warning, Message.Cause.Code: MessageCode.LspHighlightingFailed });
	}

	[Fact]
	public async Task Without_an_editor_nothing_is_installed()
	{
		using var machine = new Machine();
		machine.Publish();

		var outcome = await machine.SetUp();

		Assert.Equal([MessageCode.LspNoEditors], Codes(outcome));
		Assert.False(File.Exists(machine.ServerPath));
	}

	private static IEnumerable<MessageCode> Codes(LspOutcome outcome) => outcome.Lines.Select(line => line.Message.Code);
}
