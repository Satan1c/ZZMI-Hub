using Avalonia.Threading;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Desktop.Views;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Lsp.Support;
using HubApp = ZZMI_Hub.Gui.Desktop.App;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class AppWindow : IDisposable
{
	private readonly Machine _machine = new();

	private AppWindow(SettingsStore store, string[] arguments)
	{
		_ = AppThemes.Folder;
		View = HubApp.CreateWindow(arguments, store);
		Model = (MainViewModel)View.DataContext!;

		View.DataContext = null;
		View.DataContext = Model.WithEditorsOf(_machine, new FakePicker());
		View.Show();
	}

	public MainWindow View { get; }

	public MainViewModel Model { get; }

	public static Task Open(SettingsStore store, Func<AppWindow, Task> test, params string[] arguments) => HeadlessApp.Run(async () =>
	{
		using var window = new AppWindow(store, arguments);
		await test(window);
	});

	public static Task Open(SettingsStore store, Action<AppWindow> test, params string[] arguments) => Open(store, window =>
	{
		test(window);

		return Task.CompletedTask;
	}, arguments);

	public static Task Open(HubSettings settings, Func<AppWindow, Task> test) => HeadlessApp.Run(async () =>
	{
		using var folder = new TempFolder();
		var store = new SettingsStore(Path.Combine(folder.Path, "settings.json"));
		store.Save(settings);
		using var window = new AppWindow(store, []);

		await test(window);
	});

	public static Task Open(HubSettings settings, Action<AppWindow> test) => Open(settings, window =>
	{
		test(window);

		return Task.CompletedTask;
	});

	public void Settle()
	{
		Dispatcher.UIThread.RunJobs();
		View.UpdateLayout();
	}

	public void Dispose()
	{
		View.Close();
		_machine.Dispose();
	}
}
