using Avalonia.Controls;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class SettingsFileTests : IDisposable
{
	private const string Unfinished = """{ "DryRun": true, """;

	private readonly TempFolder _folder = new();

	private string SettingsFile => Path.Combine(_folder.Path, "settings.json");

	public void Dispose() => _folder.Dispose();

	private Task Open(Action<AppWindow> test, params string[] arguments) => AppWindow.Open(new SettingsStore(SettingsFile), test, arguments);

	private static ColumnDefinition ToolsColumn(AppWindow window) => window.View.FindControl<Grid>("Panels")!.ColumnDefinitions[0];

	[Fact]
	public async Task Closing_the_window_keeps_the_choices_for_the_next_start()
	{
		await Open(window =>
		{
			(window.Model.DryRun, window.Model.Backup) = (true, false);
			window.Model.Path = _folder.Path;
		});

		await Open(window =>
		{
			Assert.Equal((true, false), (window.Model.DryRun, window.Model.Backup));
			Assert.Equal(_folder.Path, window.Model.Path);
		});
	}

	[Fact]
	public async Task The_window_opens_as_large_as_it_was_closed()
	{
		await Open(window =>
		{
			(window.View.Width, window.View.Height) = (1300, 820);
			ToolsColumn(window).Width = new GridLength(510);
		});

		await Open(window =>
		{
			Assert.Equal((1300, 820), (window.View.Width, window.View.Height));
			Assert.Equal(510, ToolsColumn(window).Width.Value);
		});
	}

	[Fact]
	public async Task A_window_closed_maximized_opens_maximized()
	{
		await Open(window => window.View.WindowState = WindowState.Maximized);

		await Open(window => Assert.Equal(WindowState.Maximized, window.View.WindowState));
	}

	[Fact]
	public Task A_folder_given_at_the_start_wins_over_the_last_one()
	{
		new SettingsStore(SettingsFile).Save(new HubSettings { LastPath = "/before" });

		return Open(window => Assert.Equal(_folder.Path, window.Model.Path), _folder.Path);
	}

	[Fact]
	public async Task Unreadable_settings_are_told_and_left_as_they_were()
	{
		new SettingsStore(SettingsFile).Save(new HubSettings { LastPath = "/before" });
		var before = await File.ReadAllTextAsync(SettingsFile, TestContext.Current.CancellationToken);

		using (new LockedFile(SettingsFile))
			await Open(window =>
			{
				Assert.NotEmpty(window.Model.Notice);
				window.Model.DryRun = true;
			});

		Assert.Equal(before, await File.ReadAllTextAsync(SettingsFile, TestContext.Current.CancellationToken));
	}

	[Fact]
	public async Task A_folder_given_at_the_start_does_not_replace_the_status_about_the_settings()
	{
		var store = new SettingsStore(SettingsFile);
		store.Save(new HubSettings());

		using (new LockedFile(SettingsFile))
			await AppWindow.Open(store, async window =>
			{
				await window.Model.ResourcesRefresh;

				Assert.Equal(window.Model.Notice, window.Model.Status);
			}, _folder.Path);
	}

	[Fact]
	public async Task Damaged_settings_are_set_aside_and_the_window_opens()
	{
		await File.WriteAllTextAsync(SettingsFile, Unfinished, TestContext.Current.CancellationToken);

		await Open(window => Assert.False(window.Model.DryRun));

		Assert.Contains(Directory.GetFiles(_folder.Path), file => File.ReadAllText(file) == Unfinished);
	}

	[Fact]
	public async Task The_window_closes_when_the_settings_cannot_be_saved()
	{
		var file = Path.Combine(_folder.Path, "file");
		await File.WriteAllTextAsync(file, "", TestContext.Current.CancellationToken);

		await AppWindow.Open(new SettingsStore(Path.Combine(file, "settings.json")), window =>
		{
			window.View.Close();

			Assert.False(window.View.IsVisible);
		});
	}
}
