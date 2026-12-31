using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Desktop.Controls;
using ZZMI_Hub.Gui.Desktop.Theming;
using ZZMI_Hub.Gui.Desktop.Views;
using ZZMI_Hub.Gui.ViewModels.Localization;
using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Host.Api;

namespace ZZMI_Hub.Gui.Desktop;

public sealed partial class App : Application
{
	private ThemeHost? _themes;

	public static readonly string Version =
		typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "dev";

	internal ThemeHost Themes => _themes ??= new ThemeHost(this);

	public override void Initialize()
	{
		AvaloniaXamlLoader.Load(this);
		ComboBoxWheel.Register();
		NestedWheel.Register();
	}

	[ExcludeFromCodeCoverage]
	public override void OnFrameworkInitializationCompleted()
	{
		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			Open(desktop);

		base.OnFrameworkInitializationCompleted();
	}

	public static void Open(IClassicDesktopStyleApplicationLifetime desktop)
	{
		var window = CreateWindow(desktop.Args ?? []);
		desktop.MainWindow = window;
		var model = (MainViewModel)window.DataContext!;
		model.Language!.Start(Version);
		_ = model.Appearance!.Start(Version);
		_ = model.Data.Cache.Refresh();
		AfterShown(window, () => _ = model.AppUpdate.Start());
	}

	private static void AfterShown(MainWindow window, Action action)
	{
		window.Opened += Shown;

		void Shown(object? sender, EventArgs e)
		{
			window.Opened -= Shown;
			Dispatcher.UIThread.Post(action, DispatcherPriority.Background);
		}
	}

	public static MainWindow CreateWindow(IReadOnlyList<string> args, SettingsStore? store = null)
	{
		store ??= SettingsStore.Default;
		var (settings, unreadable) = Load(store);
		var canSave = unreadable is null;

		// Setting the path of the model later would let its scan replace the messages of the start.
		if (args.Count > 0)
			settings.LastPath = args[0];

		var window = new MainWindow();
		var picker = new StoragePathPicker(window);
		var model = new MainViewModel(picker, HubApi.Tools(), settings)
		{
			Appearance = new AppearanceViewModel(((App)Current!).Themes, picker, settings),
			Language = new LanguageViewModel(settings, ((App)Current!).Themes.Reveal),
			Reveal = ((App)Current!).Themes.Reveal,
			Version = Version,
		};
		if (unreadable is not null)
		{
			model.Tell(unreadable);
			model.Pin(unreadable);
		}

		window.DataContext = model;
		window.Restore(settings.Window);
		var host = new RestartHost(() => Save(store, model, window, canSave), window);
		model.RestartHost = host;
		window.Closing += (_, _) =>
		{
			if (!host.HasQuit)
				host.Save();
		};
		return window;
	}

	private static (HubSettings Settings, Message? Unreadable) Load(SettingsStore store)
	{
		try
		{
			return (store.Load(), null);
		}
		catch (Exception exception) when (SettingsStore.IsReadFailure(exception))
		{
			return (new HubSettings(), store.UnreadableMessage(exception));
		}
	}

	private static void Save(SettingsStore store, MainViewModel model, MainWindow window, bool canSave)
	{
		if (!canSave)
			return;

		var settings = model.Remember();
		window.Remember(settings.Window);
		try
		{
			store.Save(settings);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Trace.TraceWarning($"Settings not saved to {store.Path}: {exception.Message}");
		}
	}
}
