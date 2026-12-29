using ZZMI_Hub.Gui.ViewModels.Main;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class FakeRestartHost(Exception? failure = null) : IRestartHost
{
	public List<string> Calls { get; } = [];

	public Action<string?> OnStart { get; init; } = _ => { };

	public Func<bool> HasEnded { get; init; } = () => false;

	public void Save() => Calls.Add("save");

	public Func<bool> Start(string program, IReadOnlyList<string> args, string? update = null)
	{
		Calls.Add("start");
		if (failure is not null)
			throw failure;

		OnStart(update);

		return HasEnded;
	}

	public void Hide() => Calls.Add("hide");

	public void Show() => Calls.Add("show");

	public void Quit() => Calls.Add("quit");
}
