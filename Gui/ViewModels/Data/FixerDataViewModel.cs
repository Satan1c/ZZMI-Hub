using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Gui.ViewModels.Summaries;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host;

namespace ZZMI_Hub.Gui.ViewModels.Data;

public sealed partial class FixerDataViewModel(IPathPicker picker) : ObservableObject
{
	public string OutputPath { get; init; } = Path.Combine(AppFolders.Data, FixerDataStore.DefaultFileName);

	public AssetSource GitHub { get; init; } = new AssetSource.GitHub(Branch: AssetSource.BranchOf(AssetSource.DefaultRepository));

	public Func<string?> Token { get; init; } = () => null;

	public ReleaseFixerData Release { get => field ??= new(CheckedRelease.SharedClient, () => Token()); init; }

	public string AppRepository { get; init; } = ReleaseAssets.DefaultRepository;

	public string Version { get; set; } = "dev";

	[ObservableProperty]
	public partial DataSource Source { get; set; }

	public RepositoryCacheViewModel Cache { get; init; } = new();

	public AssetSource? Lods { get; set; } = new AssetSource.GitHub(AssetSource.DefaultLodRepository);

	public AssetSource.GitHub LodsOnGitHub { get; init; } = new(AssetSource.DefaultLodRepository);

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(LodsLabel))]
	public partial string? LodClone { get; set; }

	partial void OnLodCloneChanged(string? value) => Lods = value is null ? LodsOnGitHub : new AssetSource.Local(value);

	[ObservableProperty]
	public partial string? AssetClone { get; set; }

	public string LodsLabel => Lods?.Label ?? "none";

	[ObservableProperty]
	public partial string? DataPath { get; private set; }

	[ObservableProperty]
	public partial string Description { get; private set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasRows))]
	public partial IReadOnlyList<SummaryRow> Rows { get; private set; } = [];

	public bool HasRows => Rows.Count > 0;

	[ObservableProperty]
	public partial bool IsAvailable { get; private set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(UpdateCommand), nameof(DownloadFromReleaseCommand),
		nameof(GenerateFromGitHubCommand), nameof(GenerateFromLocalCommand))]
	public partial bool IsBusy { get; private set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelCommand))]
	public partial bool IsDownloading { get; private set; }

	partial void OnIsBusyChanged(bool value) => Cache.IsLocked = value;

	[ObservableProperty]
	public partial string Progress { get; private set; } = "";

	internal readonly record struct FileStamp(string? File, DateTime Written, long Length);

	private FileStamp _read;

	public void RefreshIfChanged()
	{
		if (!IsBusy && Stamp() != _read)
			Refresh();
	}

	private FileStamp Stamp() => FixerDataStore.Locate(DataPath) is { } file ? Stat(() => Info(file)) : default;

	private static FileStamp Info(string file) =>
		new FileInfo(file) is { Exists: true } info ? new FileStamp(file, info.LastWriteTimeUtc, info.Length) : default;

	internal static FileStamp Stat(Func<FileStamp> read)
	{
		try
		{
			return read();
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return default;
		}
	}

	public void Refresh()
	{
		_read = Stamp();

		if (FixerDataStore.Locate(DataPath) is null)
		{
			Show(Message.Of(MessageCode.NoFixerData, FixerDataStore.Wanted(DataPath)).SentenceWithHint(), [], false);
			return;
		}

		try
		{
			Show("", SummaryRows.Of(FixerDataSource.Load(DataPath).Description) ?? [], true);
		}
		catch (MessageException exception)
		{
			Show(exception.Sentence(), [], false);
		}
	}

	private void Show(string description, IReadOnlyList<SummaryRow> rows, bool available) =>
		(Description, Rows, IsAvailable) = (description, rows, available);

	public void Use(string? path)
	{
		DataPath = path;
		Refresh();
	}

	[RelayCommand]
	private async Task Choose()
	{
		if (await picker.PickFile("Choose fixer data") is { } file)
			Use(file);
	}

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task Update() => Source switch
	{
		DataSource.Release => DownloadFromRelease(),
		DataSource.GitHub => GenerateFromGitHub(),
		_ => GenerateFromStoredClone(),
	};

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task DownloadFromRelease()
	{
		Source = DataSource.Release;
		return Download();
	}

	[RelayCommand(CanExecute = nameof(CanStart))]
	private Task GenerateFromGitHub()
	{
		Source = DataSource.GitHub;
		return Generate(GitHub);
	}

	[RelayCommand(CanExecute = nameof(CanStart))]
	private async Task GenerateFromLocal()
	{
		if (await picker.PickFolder("Choose a clone of ZZ-Model-Importer-Assets") is not { } folder)
			return;

		await GenerateFromClone(folder);
	}

	private Task GenerateFromStoredClone() =>
		AssetClone is { } clone && Directory.Exists(clone) ? GenerateFromClone(clone) : GenerateFromLocal();

	private Task GenerateFromClone(string folder)
	{
		Source = DataSource.LocalClone;
		AssetClone = folder;
		return Generate(new AssetSource.Local(folder));
	}

	[RelayCommand(CanExecute = nameof(CanCancel))]
	private void Cancel() => _cancel?.Invoke();

	[RelayCommand]
	private async Task ChooseLodClone()
	{
		if (await picker.PickFolder("Choose a clone of the LoDs repository") is { } folder)
			LodClone = folder;
	}

	[RelayCommand]
	private void UseGitHubLods() => LodClone = null;

	private bool CanStart() => !IsBusy;

	private bool CanCancel() => IsDownloading;

	private Action? _cancel;

	private async Task Download()
	{
		IsBusy = IsDownloading = true;
		Progress = Words.Of(Message.Of(MessageCode.FixerDataDownloading));

		var reload = true;
		using var cancel = new CancellationTokenSource();
		_cancel = cancel.Cancel;

		try
		{
			var result = await Release.Download(AppRepository, Version, OutputPath, cancel.Token);

			reload = result.Changed || !result.Succeeded || DataPath != OutputPath;

			if (result.Succeeded)
				DataPath = OutputPath;

			Progress = result.Message.Sentence();
		}
		catch (OperationCanceledException)
		{
			Progress = Message.Of(MessageCode.Cancelled).Sentence();
		}
		finally
		{
			_cancel = null;
			IsBusy = IsDownloading = false;
			if (reload)
				Refresh();
		}
	}

	private async Task Generate(AssetSource source)
	{
		IsBusy = true;

		// Progress<T> can still deliver reports after the work has ended, and they must not replace the result.
		var progress = new Progress<string>(line =>
		{
			if (IsBusy)
				Progress = line;
		});

		try
		{
			var output = OutputPath;
			var characters = await Task.Run(() => Build(source, Lods, output, progress));
			DataPath = output;
			Progress = Message.Of(MessageCode.FixerDataGenerated, characters, output).Sentence();
		}
		catch (Exception exception)
		{
			Progress = Message.Of(MessageCode.GenerationFailed).Because(Message.From(exception)).Sentence();
		}
		finally
		{
			IsBusy = false;
			Refresh();
			await Cache.Refresh();
		}
	}

	private static int Build(AssetSource source, AssetSource? lods, string output, IProgress<string> progress)
	{
		var options = new GeneratorOptions();
		using var repository = source.Open(progress);
		var database = FixerDataGenerator.Generate(repository, source.Label, options, progress);
		if (lods is not null)
		{
			using var lodRepository = lods.Open(progress);
			LodGenerator.Add(database, repository, lodRepository, lods.Label, options, progress);
		}

		Directory.CreateDirectory(Path.GetDirectoryName(output)!);
		database.Save(output);
		return database.Characters.Count;
	}
}
