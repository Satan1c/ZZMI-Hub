using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class VsCodeTests
{
	private const string Client = "xxmi-lang.xxmi-lang";
	private const string Highlighting = "AGMG.migoto-ini";

	[Theory]
	[InlineData("vscode", "code", ".vscode")]
	[InlineData("vscode-insiders", "code-insiders", ".vscode-insiders")]
	[InlineData("vscodium", "codium", ".vscode-oss")]
	public async Task The_set_up_installs_the_language_server_and_highlighting_extensions(string editor, string command, string folder)
	{
		using var machine = new Machine();
		var code = machine.AddVsCode(command, folder);
		await machine.InstallRelease();

		var result = await machine.Apply(editor);

		Assert.True(result.Success);
		Assert.Empty(result.Warnings);
		Assert.Equal(("1.0.1", "0.13.1"), (code.Version(Client), code.Version(Highlighting)));
		Assert.True((await machine.Status(editor)).IsSetUp);
	}

	[Fact]
	public async Task An_extension_the_editor_refuses_fails_the_set_up_with_its_reason()
	{
		using var machine = new Machine();
		machine.AddVsCode().Refused = "xxmi-lang";
		await machine.InstallRelease();

		var result = await machine.Apply("vscode");

		Assert.False(result.Success);
		Assert.Equal((MessageCode.LspExtensionFailed, true), (result.Error!.Code, result.Error.Cause is not null));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Without_highlighting_the_server_is_set_up_and_a_warning_says_so(bool refused)
	{
		using var machine = new Machine();
		var code = machine.AddVsCode();
		await machine.InstallRelease();
		code.Refused = refused ? "migoto-ini" : null;
		machine.Web.IsDown = !refused;

		var result = await machine.Apply("vscode");

		Assert.True(result.Success);
		Assert.Equal(MessageCode.LspHighlightingFailed, Assert.Single(result.Warnings).Code);
		var status = await machine.Status("vscode");
		Assert.Equal((PieceKind.Installed, PieceKind.Missing), (status.Client.Kind, status.Highlighting.Kind));
	}

	[Fact]
	public async Task A_highlighting_extension_without_colours_counts_as_missing()
	{
		using var machine = new Machine();
		machine.AddVsCode().Install(Highlighting, "0.13.1", """{ "contributes": {} }""");

		Assert.Equal(PieceKind.Missing, (await machine.Status("vscode")).Highlighting.Kind);
	}

	[Fact]
	public async Task A_portable_install_is_read_from_its_own_extensions()
	{
		using var machine = new Machine();
		var folder = machine.Folder("portable");
		var code = new FakeVsCode(machine.Folder("portable", "data", "extensions"));
		machine.AddProgram(Path.Combine(folder, "bin", "code"), code.Answer);
		await machine.ChooseFolder("vscode", folder);
		await machine.InstallRelease();

		await machine.Apply("vscode");

		Assert.True((await machine.Status("vscode")).IsSetUp);
	}
}
