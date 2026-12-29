using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Gui.Desktop.Views;
using ZZMI_Hub.Gui.ViewModels.Main;

namespace ZZMI_Hub.Gui.Desktop;

internal sealed class RestartHost(Action save, MainWindow window) : IRestartHost
{
	public bool HasQuit { get; private set; }

	public void Save() => save();

	[ExcludeFromCodeCoverage]
	public Func<bool> Start(string program, IReadOnlyList<string> args, string? update = null)
	{
		var start = new ProcessStartInfo(program) { UseShellExecute = false };
		start.Environment[RunningProgram.UpdateVariable] = update;
		foreach (var arg in args)
			start.ArgumentList.Add(arg);

		var process = Process.Start(start)!;

		return () => process.HasExited;
	}

	public void Hide() => window.Hide();

	public void Show() => window.Show();

	public void Quit()
	{
		HasQuit = true;
		window.Close();
	}
}
