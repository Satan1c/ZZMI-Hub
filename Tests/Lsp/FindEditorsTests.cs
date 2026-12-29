using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class FindEditorsTests
{
	[Fact]
	public void The_app_offers_the_editors_of_its_guide()
	{
		using var web = new App.FakeGitHub();

		Assert.Equal(
			["vscode", "vscode-insiders", "vscodium", "neovim", "kate", "sublime", "notepadpp"],
			EditorSetups.All(web.Client).Select(editor => editor.Id));
	}

	[Theory]
	[InlineData("vscode", "code")]
	[InlineData("vscode-insiders", "code-insiders")]
	[InlineData("vscodium", "codium")]
	[InlineData("neovim", "nvim")]
	[InlineData("kate", "kate")]
	[InlineData("sublime", "subl")]
	public async Task An_editor_on_the_path_is_found(string editor, string command)
	{
		using var machine = new Machine();
		var before = await machine.Status(editor);
		var program = machine.AddToPath(command);

		var after = await machine.Status(editor);

		Assert.False(before.Found);
		Assert.Equal((EditorSource.Path, program), (after.Source, after.Cli));
		Assert.False(after.IsSetUp);
	}

	[Theory]
	[InlineData(Platform.Windows, "vscode", "local/Programs/Microsoft VS Code/bin/code.cmd")]
	[InlineData(Platform.Windows, "sublime", "programs/Sublime Text/sublime_text.exe")]
	[InlineData(Platform.Windows, "notepadpp", "programs/Notepad++/notepad++.exe")]
	[InlineData(Platform.Windows, "notepadpp", "programs86/Notepad++/notepad++.exe")]
	[InlineData(Platform.Linux, "sublime", "system/opt/sublime_text/sublime_text")]
	[InlineData(Platform.MacOs, "sublime", "system/Applications/Sublime Text.app/Contents/MacOS/sublime_text")]
	public async Task An_editor_in_its_usual_folder_is_found_without_the_path(string os, string editor, string program)
	{
		using var machine = new Machine(os);
		machine.Variables["ProgramFiles"] = machine.Folder("programs");
		machine.Variables["ProgramFiles(x86)"] = machine.Folder("programs86");
		machine.AddProgram(Path.Combine(machine.Folder(), program));

		Assert.True((await machine.Status(editor)).Found);
	}

	[Fact]
	public async Task Notepad_plus_plus_is_found_where_the_registry_says()
	{
		using var machine = new Machine(Platform.Windows);
		machine.Registered["notepad++.exe"] = Path.Combine(machine.Folder("elsewhere"), "notepad++.exe");
		var uninstalled = await machine.Status("notepadpp");
		machine.AddProgram(machine.Registered["notepad++.exe"]);

		Assert.False(uninstalled.Found);
		Assert.True((await machine.Status("notepadpp")).Found);
	}

	[Theory]
	[InlineData("neovim", ".config/nvim")]
	[InlineData("kate", ".config/kate")]
	[InlineData("kate", ".var/app/org.kde.kate/config/kate")]
	public async Task An_editor_known_only_by_its_settings_folder_is_found(string editor, string settings)
	{
		using var machine = new Machine();
		await machine.InstallRelease();
		Directory.CreateDirectory(Path.Combine(machine.Home, settings));

		Assert.Equal(EditorSource.Configuration, (await machine.Status(editor)).Source);
	}

	[Fact]
	public async Task Editor_files_that_cannot_be_read_do_not_stop_the_search()
	{
		using var machine = new Machine();
		await machine.InstallRelease();
		Machine.Write(Path.Combine(machine.Folder("cache", XxmiRelease.Version, "editors"), "manifest.json"), "{ broken");
		machine.AddToPath("nvim");

		Assert.True((await machine.Status("neovim")).Found);
	}

	[Theory]
	[InlineData("vscode")]
	[InlineData("sublime")]
	[InlineData("notepadpp")]
	public async Task An_editor_that_is_not_there_cannot_be_set_up(string editor)
	{
		using var machine = new Machine(Platform.Windows);
		await machine.InstallRelease();

		var result = await machine.Apply(editor);

		Assert.False(result.Success);
		Assert.Equal(MessageCode.LspEditorNotFound, result.Error!.Code);
	}

	[Theory]
	[InlineData(Platform.Windows, true)]
	[InlineData(Platform.Linux, false)]
	[InlineData(Platform.MacOs, false)]
	public void Notepad_plus_plus_is_offered_on_windows_only(string os, bool offered)
	{
		using var machine = new Machine(os);

		Assert.Equal(offered, machine.Editor("notepadpp").IsSupported);
	}
}
