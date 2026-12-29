using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;

namespace ZZMI_Hub.Gui.ViewModels.LanguageServer;

public sealed partial class EditorSetupViewModel(
	IEditorSetup editor, Func<EditorSetupViewModel, Task> setUp, Func<EditorSetupViewModel, Task> chooseFolder,
	Func<EditorSetupViewModel, Task> clearFolder) : ObservableObject
{
	public IEditorSetup Editor { get; } = editor;

	public string Name => Editor.Name;

	[ObservableProperty]
	public partial string Status { get; private set; } = "";

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SetUpCommand))]
	public partial bool IsDetected { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasCustomFolder))]
	public partial string? CustomFolder { get; private set; }

	public bool HasCustomFolder => CustomFolder is not null;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SetUpCommand), nameof(ChooseFolderCommand), nameof(ClearFolderCommand))]
	public partial bool IsLocked { get; set; }

	public void Apply(EditorStatus status, string text) => (IsDetected, CustomFolder, Status) = (status.Found, status.CustomFolder, text);

	[RelayCommand(CanExecute = nameof(CanSetUp))]
	private Task SetUp() => setUp(this);

	[RelayCommand(CanExecute = nameof(CanChange))]
	private Task ChooseFolder() => chooseFolder(this);

	[RelayCommand(CanExecute = nameof(CanChange))]
	private Task ClearFolder() => clearFolder(this);

	private bool CanSetUp() => IsDetected && !IsLocked;

	private bool CanChange() => !IsLocked;
}
