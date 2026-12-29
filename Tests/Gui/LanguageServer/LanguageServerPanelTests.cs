using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.LanguageServer;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Gui.LanguageServer;

[Trait("Area", "Gui")]
public sealed class LanguageServerPanelTests : IDisposable
{
	private const string Neovim = "neovim";
	private const string Sublime = "sublime";

	private readonly Machine _machine = new();
	private readonly FakePicker _picker = new();

	private LanguageServerViewModel Model => field ??= new LanguageServerViewModel(_machine.Installer, _machine.Editors, _picker);

	public void Dispose() => _machine.Dispose();

	private EditorSetupViewModel Row(string id) => Model.Editors.Single(row => row.Editor.Id == id);

	private async Task<bool> IsSetUp(string id) => (await _machine.Status(id)).IsSetUp;

	private string Choose(string program = "")
	{
		var folder = _machine.Folder("chosen");
		if (program != "")
			_machine.AddProgram(Path.Combine(folder, program));
		_picker.Folders.Enqueue(folder);

		return folder;
	}

	[Fact]
	public async Task Opening_the_panel_reads_the_computer_without_the_network()
	{
		_machine.AddToPath("nvim");

		await Model.Refresh();

		Assert.True(Row(Neovim).SetUpCommand.CanExecute(null));
		Assert.False(Row(Sublime).SetUpCommand.CanExecute(null));
		Assert.Empty(_machine.Web.Asked);
	}

	[Fact]
	public void Editors_the_system_cannot_run_are_not_offered()
	{
		Assert.DoesNotContain(Model.Editors, row => row.Editor.Id == "notepadpp");
	}

	[Fact]
	public async Task Installing_shows_the_version_and_then_offers_an_update_instead()
	{
		_machine.Publish();
		await Model.Refresh();
		var before = Model.InstallLabel;

		await Model.InstallCommand.ExecuteAsync(null);

		Assert.Contains(XxmiRelease.Version, Model.Status);
		Assert.NotEqual(before, Model.InstallLabel);
	}

	[Fact]
	public async Task A_failed_install_is_shown_as_a_problem()
	{
		_machine.Web.IsDown = true;

		await Model.InstallCommand.ExecuteAsync(null);

		Assert.True(Model.ResultHasProblems);
		Assert.NotEmpty(Model.Result);
	}

	[Fact]
	public async Task Checking_for_updates_shows_the_newer_version()
	{
		await _machine.InstallRelease();
		_machine.Publish(XxmiRelease.Newer);
		await Model.Refresh();
		Assert.DoesNotContain(XxmiRelease.Newer, Model.Status);

		await Model.CheckCommand.ExecuteAsync(null);

		Assert.Contains(XxmiRelease.Newer, Model.Status);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Checking_the_server_shows_whether_it_answers(bool works)
	{
		await _machine.InstallRelease();
		if (!works)
			_machine.Server = (_, _) => new ProgramAnswer(1);

		await Model.CheckServerCommand.ExecuteAsync(null);

		Assert.NotEmpty(Model.Result);
		Assert.Equal(!works, Model.ResultHasProblems);
	}

	[Fact]
	public async Task Setting_up_all_takes_only_the_editors_found()
	{
		_machine.AddToPath("nvim");
		_machine.Publish();
		await Model.Refresh();
		var before = Row(Neovim).Status;

		await Model.SetUpAllCommand.ExecuteAsync(null);

		Assert.True(await IsSetUp(Neovim));
		Assert.False(await IsSetUp(Sublime));
		Assert.NotEqual(before, Row(Neovim).Status);
	}

	[Fact]
	public async Task One_editor_can_be_set_up_alone()
	{
		_machine.AddToPath("nvim");
		_machine.AddVsCode();
		_machine.Publish();
		await Model.Refresh();

		await Row(Neovim).SetUpCommand.ExecuteAsync(null);

		Assert.True(await IsSetUp(Neovim));
		Assert.False(await IsSetUp("vscode"));
	}

	[Fact]
	public async Task Setting_up_without_an_editor_says_so_and_downloads_nothing()
	{
		_machine.Publish();
		await Model.Refresh();

		await Model.SetUpAllCommand.ExecuteAsync(null);

		Assert.NotEmpty(Model.Result);
		Assert.Empty(_machine.Web.Asked);
	}

	[Fact]
	public async Task The_status_of_an_editor_does_not_repeat_its_name()
	{
		_machine.AddToPath("nvim");

		await Model.Refresh();

		Assert.All(Model.Editors, row => Assert.DoesNotContain(row.Name, row.Status));
	}

	[Fact]
	public async Task An_editor_folder_can_be_chosen_and_cleared()
	{
		var folder = Choose("bin/nvim");
		await Model.Refresh();

		await Row(Neovim).ChooseFolderCommand.ExecuteAsync(null);
		Assert.Equal((folder, true), (Row(Neovim).CustomFolder, Row(Neovim).IsDetected));

		await Row(Neovim).ClearFolderCommand.ExecuteAsync(null);
		Assert.Equal((false, false), (Row(Neovim).HasCustomFolder, Row(Neovim).IsDetected));
	}

	[Fact]
	public async Task A_folder_without_the_editor_is_refused_as_a_problem()
	{
		Choose();
		await Model.Refresh();

		await Row(Neovim).ChooseFolderCommand.ExecuteAsync(null);

		Assert.True(Model.ResultHasProblems);
		Assert.False(Row(Neovim).HasCustomFolder);
	}

	[Fact]
	public async Task An_editor_folder_that_cannot_be_saved_is_shown_as_a_problem()
	{
		var folder = Choose("bin/nvim");
		await Row(Neovim).ChooseFolderCommand.ExecuteAsync(null);
		using var settings = new ReadOnlyFolder(Path.GetDirectoryName(_machine.SettingsPath)!);

		await Row(Neovim).ClearFolderCommand.ExecuteAsync(null);

		Assert.True(Model.ResultHasProblems);
		Assert.Contains(_machine.SettingsPath, Model.Result);
		Assert.Equal(folder, Row(Neovim).CustomFolder);
	}

	[Fact]
	public async Task Editor_settings_that_cannot_be_read_are_shown_as_a_problem()
	{
		var settings = Path.Combine(_machine.Home, ".config", "sublime-text", "Packages", "User", "LanguageServers.sublime-settings");
		Machine.Write(settings, "{}");
		_machine.AddToPath("subl");
		using var locked = new LockedFile(settings);

		await Model.Refresh();

		Assert.True(Model.ResultHasProblems);
		Assert.Contains(settings, Model.Result);
	}

	[Fact]
	public async Task Closing_the_folder_dialog_changes_nothing()
	{
		await Model.Refresh();

		await Row(Neovim).ChooseFolderCommand.ExecuteAsync(null);

		Assert.Equal(("", false), (Model.Result, Row(Neovim).HasCustomFolder));
	}

	[Fact]
	public async Task Nothing_else_can_be_started_while_a_download_runs()
	{
		_machine.AddToPath("nvim");
		_machine.Publish();
		await Model.Refresh();
		List<bool> offered = [];
		_machine.Web.BeforeAnswer = () =>
		{
			offered.AddRange([
				Model.InstallCommand.CanExecute(null), Model.CheckCommand.CanExecute(null), Model.SetUpAllCommand.CanExecute(null),
				Row(Neovim).SetUpCommand.CanExecute(null), Row(Neovim).ChooseFolderCommand.CanExecute(null)]);

			return Task.CompletedTask;
		};

		await Model.InstallCommand.ExecuteAsync(null);

		Assert.NotEmpty(offered);
		Assert.DoesNotContain(true, offered);
		Assert.True(Row(Neovim).SetUpCommand.CanExecute(null));
	}

	[Fact]
	public void A_system_without_a_server_build_says_so_and_offers_nothing()
	{
		var model = LanguageServerViewModel.Create(
			_machine.Web.Client, () => null, _picker, _ => throw new MessageException(MessageCode.LspNoOsBuild, "freebsd"));

		Assert.NotEmpty(model.Status);
		Assert.Empty(model.Editors);
		Assert.False(model.InstallCommand.CanExecute(null));
	}
}
