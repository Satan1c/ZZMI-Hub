using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Gui.ViewModels.Data;

public sealed partial class GitHubTokenViewModel : ObservableObject
{
	private readonly HubSettings _settings;
	private readonly Func<string, string?>? _environment;
	private int _edits;

	public GitHubTokenViewModel(HubSettings settings, Func<string, string?>? environment = null)
	{
		(_settings, _environment) = (settings, environment);
		Text = GitHubToken.Resolve(settings.GitHubToken, environment) ?? "";
	}

	public HttpClient Client { get; init; } = CheckedRelease.SharedClient;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Source))]
	public partial string Text { get; set; }

	partial void OnTextChanged(string value)
	{
		_settings.GitHubToken = value.Trim() is { Length: > 0 } pasted && pasted != FromEnvironment() ? pasted : null;
		Status = "";
		_edits++;
	}

	public string Source => GitHubToken.SourceOf(_settings.GitHubToken, _environment) switch
	{
		GitHubTokenSource.Pasted => "Pasted here",
		GitHubTokenSource.GhToken => $"From the environment variable {GitHubToken.GhVariable}",
		GitHubTokenSource.GitHubToken => $"From the environment variable {GitHubToken.GitHubVariable}",
		_ => "",
	};

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(MaskChar), nameof(ShowLabel))]
	public partial bool Shown { get; set; }

	public char MaskChar => Shown ? '\0' : '•';

	public string ShowLabel => Shown ? "Hide" : "Show";

	[RelayCommand]
	private void ToggleShown() => Shown = !Shown;

	[ObservableProperty]
	public partial string Status { get; private set; } = "";

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CheckCommand))]
	public partial bool IsChecking { get; private set; }

	public string? Current() => GitHubToken.ForRequests(_settings.GitHubToken, _environment);

	[RelayCommand(CanExecute = nameof(CanCheck))]
	private async Task Check()
	{
		IsChecking = true;
		var (edits, token) = (_edits, GitHubToken.Resolve(_settings.GitHubToken, _environment));

		try
		{
			var result = await GitHubTokenCheck.Check(Client, _settings.AppRepository, token);

			if (edits == _edits)
				Status = StatusWords(result);
		}
		finally
		{
			IsChecking = false;
		}
	}

	private bool CanCheck() => !IsChecking;

	private string StatusWords(GitHubTokenStatus status) => Wording.Words.Of(status switch
	{
		GitHubTokenStatus.Ok => Message.Of(MessageCode.TokenWorks),
		GitHubTokenStatus.Invalid => Message.Of(MessageCode.TokenRejected),
		GitHubTokenStatus.NoAccess => Message.Of(MessageCode.TokenNoAccess, _settings.AppRepository),
		GitHubTokenStatus.RateLimited => Message.Of(MessageCode.TokenRateLimited),
		GitHubTokenStatus.Unreachable => Message.Of(MessageCode.TokenUnreachable),
		_ => Message.Of(MessageCode.TokenNotSet),
	});

	private string? FromEnvironment() => GitHubToken.Resolve(null, _environment);
}
