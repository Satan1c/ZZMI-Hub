using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.Main;

public sealed partial class MainViewModel
{
	public IRestartHost? RestartHost { get; set => AppUpdate.RestartHost = field = value; }

	private readonly List<Message> _restartReasons = [];

	[ObservableProperty]
	public partial bool ShowRestart { get; private set; }

	[ObservableProperty]
	public partial string RestartText { get; private set; } = "";

	public void RequireRestart(Message reason)
	{
		if (_restartReasons.Any(listed => Same(listed, reason)))
			return;

		_restartReasons.Add(reason);
		RestartText = RestartWords();
		ShowRestart = true;
	}

	public void WithdrawRestart(Message reason)
	{
		if (_restartReasons.RemoveAll(listed => Same(listed, reason)) == 0)
			return;

		RestartText = RestartWords();
		ShowRestart &= _restartReasons.Count > 0;
	}

	private static bool Same(Message a, Message b) => a.Code == b.Code && a.Args.SequenceEqual(b.Args);

	private string RestartWords() =>
		_restartReasons.Count == 0
			? ""
			: Message.Of(MessageCode.RestartNeeded, string.Join(", ", _restartReasons.Select(Words.Of))).Sentence();

	[RelayCommand]
	private void RestartLater() => ShowRestart = false;

	private bool CanRestart() => !AppUpdate.IsInstalling;

	[RelayCommand(CanExecute = nameof(CanRestart))]
	private void RestartNow()
	{
		if (RestartHost is not { } host)
			return;

		host.Save();

		var (program, args) = Relaunch.Command(Environment.ProcessPath, Environment.GetCommandLineArgs());

		try
		{
			host.Start(program, args);
		}
		catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or PlatformNotSupportedException)
		{
			Status = Message.Of(MessageCode.CouldNotStart, program).Because(Message.From(exception)).Sentence();
			return;
		}

		host.Quit();
	}
}
