using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Setup;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.LanguageServer;

public sealed partial class LanguageServerViewModel : ObservableObject
{
	private readonly Installer? _installer;
	private readonly IReadOnlyList<IEditorSetup> _editors;
	private readonly IPathPicker _picker;

	public LanguageServerViewModel(
		Installer? installer, IReadOnlyList<IEditorSetup> editors, IPathPicker picker, string unsupported = "")
	{
		(_installer, _picker) = (installer, picker);
		_editors = [.. editors.Where(editor => editor.IsSupported)];
		Status = unsupported;
		foreach (var editor in _editors)
			Editors.Add(new EditorSetupViewModel(editor, row => SetUp([row]), ChooseFolder, ClearFolder));
	}

	public static LanguageServerViewModel Create(
		HttpClient client, Func<string?> token, IPathPicker picker, Func<HttpClient, IReadOnlyList<IEditorSetup>>? editors = null)
	{
		try
		{
			return new LanguageServerViewModel(new Installer(client, token), (editors ?? EditorSetups.All)(client), picker);
		}
		catch (MessageException exception)
		{
			return new LanguageServerViewModel(null, [], picker, LspMessages.Unsupported(exception).Sentence());
		}
	}

	public ObservableCollection<EditorSetupViewModel> Editors { get; } = [];

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(CheckServerCommand), nameof(InstallCommand), nameof(SetUpAllCommand))]
	public partial bool IsBusy { get; private set; }

	[ObservableProperty]
	public partial string Status { get; private set; } = "";

	[ObservableProperty]
	public partial string Result { get; private set; } = "";

	[ObservableProperty]
	public partial bool ResultHasProblems { get; private set; }

	[ObservableProperty]
	public partial string InstallLabel { get; private set; } = "Install";

	public Task Refresh() => _installer is null ? Task.CompletedTask : Run(() => Load(checkLatest: false));

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task Check() => Run(() => Load(checkLatest: true));

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task CheckServer() => Run(async () =>
	{
		var check = await Load(checkLatest: false, checkServer: true)
			?? throw new InvalidOperationException("Asking for the server check returned none.");
		Show([Line(check.Message, check.Working)]);
	});

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task Install() => Run(async () =>
	{
		Show(LspMessages.Install(await _installer!.Install()));
		await Load(checkLatest: false);
	});

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task SetUpAll() => SetUp([.. Editors.Where(row => row.IsDetected)]);

	private bool CanStart() => !IsBusy && _installer is not null;

	private Task SetUp(List<EditorSetupViewModel> rows) => Run(async () =>
	{
		var outcome = await LspSetUp.Run(_installer!, [.. rows.Select(row => row.Editor)]);
		Show(outcome.Lines);
		await Load(checkLatest: false);
	});

	private Task ChooseFolder(EditorSetupViewModel row) => Run(async () =>
	{
		if (await _picker.PickFolder($"Choose the folder {row.Name} is installed in") is not { } folder)
			return;

		var result = await row.Editor.SetFolder(folder);
		Show([Line(result.Message, result.Success)]);
		await Load(checkLatest: false);
	});

	private Task ClearFolder(EditorSetupViewModel row) => Run(async () =>
	{
		var result = row.Editor.ClearFolder();
		Show([Line(result.Message, result.Success)]);
		await Load(checkLatest: false);
	});

	private async Task<ServerCheck?> Load(bool checkLatest, bool checkServer = false)
	{
		var overview = await Task.Run(() => Overview.Read(_installer!, _editors, checkLatest, checkServer));

		Status = Text(LspMessages.Status(overview.Server));
		InstallLabel = overview.Server.Installed ? "Update" : "Install";
		for (var i = 0; i < Editors.Count; i++)
			Editors[i].Apply(overview.Editors[i], Text(LspMessages.EditorRow(overview.Editors[i])));

		return overview.ServerCheck;
	}

	private static LspLine Line(Message message, bool ok) => new(message, ok ? LspLevel.Info : LspLevel.Warning);

	private void Show(IReadOnlyList<LspLine> lines)
	{
		Result = Text(lines);
		ResultHasProblems = lines.Any(line => line.Level != LspLevel.Info);
	}

	private static string Text(IEnumerable<LspLine> lines) => string.Join("\n", lines.Select(line => line.Message.Sentence()));

	private async Task Run(Func<Task> work)
	{
		IsBusy = true;
		foreach (var row in Editors)
			row.IsLocked = true;

		try
		{
			await work();
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Show([Line(Message.From(exception), ok: false)]);
		}
		finally
		{
			IsBusy = false;
			foreach (var row in Editors)
				row.IsLocked = false;
		}
	}
}
