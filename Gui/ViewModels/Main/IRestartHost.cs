namespace ZZMI_Hub.Gui.ViewModels.Main;

public interface IRestartHost
{
	void Save();

	Func<bool> Start(string program, IReadOnlyList<string> args, string? update = null);

	void Hide();

	void Show();

	void Quit();
}
