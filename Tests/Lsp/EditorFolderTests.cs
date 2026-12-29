using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class EditorFolderTests
{
	[Theory]
	[InlineData(Platform.Linux, "vscode", "bin/code")]
	[InlineData(Platform.Windows, "vscode", "bin/code.cmd")]
	[InlineData(Platform.MacOs, "vscode", "Contents/Resources/app/bin/code")]
	[InlineData(Platform.Linux, "vscodium", "bin/codium")]
	[InlineData(Platform.Linux, "neovim", "bin/nvim")]
	[InlineData(Platform.Windows, "neovim", "bin/nvim.exe")]
	[InlineData(Platform.Linux, "kate", "bin/kate")]
	[InlineData(Platform.Linux, "sublime", "sublime_text")]
	[InlineData(Platform.MacOs, "sublime", "Contents/MacOS/sublime_text")]
	[InlineData(Platform.Windows, "sublime", "sublime_text.exe")]
	[InlineData(Platform.Windows, "notepadpp", "notepad++.exe")]
	public async Task A_chosen_folder_is_used_and_remembered(string os, string editor, string program)
	{
		using var machine = new Machine(os);
		var folder = machine.Folder("chosen");
		var path = machine.AddProgram(Path.Combine(folder, program));

		var result = await machine.ChooseFolder(editor, folder);

		Assert.True(result.Success, result.Message.ToString());
		var status = await machine.Status(editor);
		Assert.Equal((EditorSource.CustomFolder, path, folder), (status.Source, status.Cli, status.CustomFolder));
		Assert.Equal(folder, Settings(machine).EditorFolders[editor]);
	}

	[Fact]
	public async Task A_chosen_folder_wins_over_the_path_until_it_is_cleared()
	{
		using var machine = new Machine();
		machine.AddToPath("code");
		machine.AddProgram(Path.Combine(machine.Folder("chosen"), "bin", "code"));
		await machine.ChooseFolder("vscode", machine.Folder("chosen"));
		var chosen = await machine.Status("vscode");

		var cleared = machine.Editor("vscode").ClearFolder();

		Assert.True(cleared.Success);
		Assert.Equal(EditorSource.CustomFolder, chosen.Source);
		Assert.Equal(EditorSource.Path, (await machine.Status("vscode")).Source);
	}

	[Fact]
	public async Task A_chosen_folder_that_lost_its_editor_falls_back_to_the_path_and_is_still_shown()
	{
		using var machine = new Machine();
		machine.AddToPath("code");
		var folder = machine.Folder("chosen");
		var program = machine.AddProgram(Path.Combine(folder, "bin", "code"));
		await machine.ChooseFolder("vscode", folder);
		File.Delete(program);

		var status = await machine.Status("vscode");

		Assert.Equal((EditorSource.Path, folder), (status.Source, status.CustomFolder));
	}

	[Fact]
	public async Task Choosing_a_folder_keeps_the_other_settings()
	{
		using var machine = new Machine();
		new SettingsStore(machine.SettingsPath).Save(new HubSettings { LastPath = "/mods", EditorFolders = { ["kate"] = "/kate" } });
		machine.AddProgram(Path.Combine(machine.Folder("chosen"), "bin", "code"));

		await machine.ChooseFolder("vscode", machine.Folder("chosen"));

		Assert.Equal(("/mods", "/kate"), (Settings(machine).LastPath, Settings(machine).EditorFolders["kate"]));
	}

	[Fact]
	public async Task A_folder_that_is_not_there_is_refused()
	{
		using var machine = new Machine();

		await AssertRefused(machine, "vscode", Path.Combine(machine.Home, "gone"), MessageCode.PathMissing);
	}

	[Theory]
	[InlineData("vscode")]
	[InlineData("neovim")]
	[InlineData("sublime")]
	public async Task A_folder_without_the_editor_is_refused(string editor)
	{
		using var machine = new Machine();

		await AssertRefused(machine, editor, machine.Folder("empty"), MessageCode.LspFolderNoCli);
	}

	[Fact]
	public async Task An_editor_that_does_not_start_is_refused_with_its_reason()
	{
		using var machine = new Machine();
		var folder = machine.Folder("chosen");
		machine.AddProgram(Path.Combine(folder, "bin", "code"), (_, _) => new ProgramAnswer(1, Error: "Bad CPU type"));

		var result = await AssertRefused(machine, "vscode", folder, MessageCode.LspCliWontRun);

		Assert.Equal(["Bad CPU type"], result.Message.Cause!.Args);
	}

	[Theory]
	[InlineData("sublime", "sublime_text.exe")]
	[InlineData("notepadpp", "notepad++.exe")]
	public async Task Editors_that_would_open_a_window_are_not_started(string editor, string program)
	{
		using var machine = new Machine(Platform.Windows);
		machine.AddProgram(Path.Combine(machine.Folder("chosen"), program));

		await machine.ChooseFolder(editor, machine.Folder("chosen"));

		Assert.Empty(machine.Runs);
	}

	[Fact]
	public async Task A_folder_is_refused_when_the_editors_settings_cannot_be_written()
	{
		using var machine = new Machine();
		var folder = machine.Folder("chosen");
		machine.AddProgram(Path.Combine(folder, "bin", "code"));
		using var extensions = new ReadOnlyFolder(machine.Folder("home", ".vscode", "extensions"));

		await AssertRefused(machine, "vscode", folder, MessageCode.LspFolderNotWritable);
	}

	[Fact]
	public async Task Checking_a_folder_leaves_nothing_behind()
	{
		using var machine = new Machine();
		machine.AddProgram(Path.Combine(machine.Folder("chosen"), "bin", "code"));

		await machine.ChooseFolder("vscode", machine.Folder("chosen"));

		Assert.Empty(Directory.GetFileSystemEntries(machine.Home));
	}

	[Fact]
	public async Task Without_a_settings_folder_a_choice_is_refused_and_clearing_does_nothing()
	{
		using var machine = new Machine();
		machine.AddProgram(Path.Combine(machine.Folder("chosen"), "bin", "code"));
		Directory.Delete(Path.GetDirectoryName(machine.SettingsPath)!);

		var chosen = await machine.ChooseFolder("vscode", machine.Folder("chosen"));
		var cleared = machine.Editor("vscode").ClearFolder();

		Assert.Equal((false, MessageCode.LspSettingsFolderMissing), (chosen.Success, chosen.Message.Code));
		Assert.True(cleared.Success);
		Assert.False(Directory.Exists(Path.GetDirectoryName(machine.SettingsPath)));
	}

	[Fact]
	public async Task Notepad_plus_plus_takes_no_folder_on_other_systems()
	{
		using var machine = new Machine();
		machine.AddProgram(Path.Combine(machine.Folder("chosen"), "notepad++.exe"));

		await AssertRefused(machine, "notepadpp", machine.Folder("chosen"), MessageCode.LspEditorUnsupportedSystem);
	}

	private static HubSettings Settings(Machine machine) => new SettingsStore(machine.SettingsPath).Read()!;

	private static async Task<EditorFolderResult> AssertRefused(Machine machine, string editor, string folder, MessageCode reason)
	{
		var result = await machine.ChooseFolder(editor, folder);

		Assert.Equal((false, reason), (result.Success, result.Message.Code));
		Assert.False(File.Exists(machine.SettingsPath));

		return result;
	}
}
