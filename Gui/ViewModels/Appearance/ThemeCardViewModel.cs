using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.Appearance;

public sealed partial class ThemeCardViewModel(Theme theme, Action<ThemeCardViewModel> select) : ObservableObject
{
	public Theme Theme { get; } = theme;

	public string Id => Theme.Id;

	public string Name => Theme.Name;

	public bool IsSupported => Theme.IsSupported;

	public string Note => NoteOf(Theme);

	internal static string NoteOf(Theme theme) => theme.Problems.Count switch
	{
		0 => BaseNoteOf(theme),
		1 => $"{BaseNoteOf(theme)} · 1 problem",
		var count => $"{BaseNoteOf(theme)} · {count} problems",
	};

	private static string BaseNoteOf(Theme theme) => theme switch
	{
		{ Unsupported: { } reason } => Message.Of(MessageCode.Unusable, theme.Name).Because(reason).Sentence(),
		{ Folder: null } => "Built in; used until a theme loads",
		_ => $"{theme.Manifest.Author} · v{theme.Manifest.Version}",
	};

	public string Ground => Theme.Text("colors.ground");

	public string Surface => Theme.Text("colors.surface");

	public string Act => Theme.Text("colors.act");

	public string Select => Theme.Text("colors.select");

	[ObservableProperty]
	public partial bool IsSelected { get; set; }

	[RelayCommand(CanExecute = nameof(IsSupported))]
	private void Choose() => select(this);
}
