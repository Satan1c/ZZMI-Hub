using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Gui.ViewModels.Localization;

public sealed record LanguageChoice(string Id, string Label);

public sealed partial class LanguageViewModel : ObservableObject
{
	private readonly Action<string> _reveal;
	private readonly LanguageUpdates _updates;
	private IReadOnlyList<string> _folderProblems = [];
	private readonly string? _startedWith;
	private bool _startedWithChanged;
	private bool _showing;

	public LanguageViewModel(
		HubSettings settings, Action<string> reveal, string? folder = null, PackUpdater? updater = null)
	{
		_reveal = reveal;
		_updates = new LanguageUpdates(updater ?? new PackUpdater());
		Folder = folder ?? AppFolders.Languages;
		Updates = new PackUpdatesViewModel(UpdatableLanguages, Folder, Reload);
		List();
		Selected = Choices.FirstOrDefault(c => c.Id == settings.Language) ?? Choices[0];
		_startedWith = Selected.Id;
	}

	public string Folder { get; }

	public PackUpdatesViewModel Updates { get; }

	public Action<Message>? RequireRestart { get; set; }

	public Action<Message>? WithdrawRestart { get; set; }

	[ObservableProperty]
	public partial IReadOnlyList<LanguageChoice> Choices { get; private set; } = [];

	[ObservableProperty]
	public partial LanguageChoice? Selected { get; set; }

	[ObservableProperty]
	public partial string? Warning { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasProblems))]
	public partial IReadOnlyList<string> Problems { get; private set; } = [];

	public bool HasProblems => Problems.Count > 0;

	public void Start(string version)
	{
		var failure = WriteReference(version);

		Relist();
		if (failure is not null)
			Problems = [.. Problems, failure];
	}

	private string? WriteReference(string version)
	{
		try
		{
			Languages.WriteReference(Folder, version);
			return null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return Message.Of(MessageCode.CouldNotWrite, Path.Combine(Folder, Language.EnglishId)).Because(Message.From(exception)).Sentence();
		}
	}

	public void Rescan()
	{
		var chosen = Selected;

		// A bound list can clear Selected when Choices changes, which must not count as a choice of the user.
		_showing = true;
		try
		{
			List(chosen);
			Selected = Choices.FirstOrDefault(c => c.Id == chosen?.Id) ?? chosen;
		}
		finally
		{
			_showing = false;
		}

		ShowProblems();
	}

	private void Reload()
	{
		var before = Language.Current;
		Relist();
		Apply(Selected);

		_startedWithChanged |= Selected?.Id == _startedWith && WordsDiffer(before, Language.Current);
		SyncRestart();
	}

	private static bool WordsDiffer(Language before, Language now) =>
		Enum.GetValues<MessageCode>().Any(code => before.Template(code) != now.Template(code));

	private void SyncRestart()
	{
		var reason = Message.Of(MessageCode.RestartForLanguage);

		if (_startedWithChanged || Selected?.Id != _startedWith)
			RequireRestart?.Invoke(reason);
		else
			WithdrawRestart?.Invoke(reason);
	}

	private void Relist()
	{
		var selected = Selected?.Id;
		List();
		Selected = Choices.FirstOrDefault(c => c.Id == selected) ?? Choices[0];
	}

	private List<UpdatablePack> UpdatableLanguages() =>
	[
		.. LanguageUpdates.Updatable(Folder).Select(language => new UpdatablePack(
			LanguageUpdates.NameOf(language),
			cancel => _updates.Check(language, Folder, cancel),
			cancel => _updates.Apply(language, Folder, cancel))),
	];

	[RelayCommand]
	private void OpenFolder()
	{
		if (FolderReveal.Create(_reveal, Folder) is { } failure)
			Warning = failure;
	}

	public void Remember(HubSettings settings) => settings.Language = Selected?.Id is Language.EnglishId ? null : Selected?.Id;

	partial void OnSelectedChanged(LanguageChoice? value)
	{
		if (_showing)
			return;

		Apply(value);

		if (_startedWith is not null)
			SyncRestart();
	}

	private void Apply(LanguageChoice? value)
	{
		Language.Current = Languages.Load(Folder, value?.Id);
		Warning = Language.Current.Warning is { } warning ? warning.Sentence() : null;
		ShowProblems();
	}

	private void ShowProblems() => Problems = [.. Language.Current.Problems.Select(Words.Sentence), .. _folderProblems];

	private void List(LanguageChoice? keep = null)
	{
		var (installed, problems) = Languages.List(Folder);
		_folderProblems = [.. problems.Select(Words.Sentence)];
		LanguageChoice[] choices =
		[
			new LanguageChoice(Language.EnglishId, $"{Language.English.Name} · built in"),
			.. installed.Select(l => new LanguageChoice(l.Id, Label(l.Manifest))),
		];

		if (keep is not null && choices.All(c => c.Id != keep.Id))
			choices = [.. choices, keep];

		if (!choices.SequenceEqual(Choices))
			Choices = choices;
	}

	private static string Label(LanguageManifest manifest) =>
		manifest.Author.Length > 0 ? $"{manifest.Name} · {manifest.Author} · v{manifest.Version}" : $"{manifest.Name} · v{manifest.Version}";
}
