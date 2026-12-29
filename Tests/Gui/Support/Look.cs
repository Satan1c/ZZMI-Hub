using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class Look : IDisposable
{
	public Look(HubSettings? settings = null)
	{
		Settings = settings ?? new HubSettings();
		Model = Open();
	}

	public HubSettings Settings { get; }

	public AppearanceViewModel Model { get; private set; }

	public FakeThemeHost Host { get; } = new();

	public FakePicker Picker { get; } = new();

	public FakeGitHub Web { get; } = new();

	public ThemeFolder Folder { get; } = new();

	public string Themes => Folder.Root;

	public string AppFolder => Path.Combine(Folder.Outside, "app");

	public string Act => Host.Shown!.Text("colors.act");

	public AppearanceViewModel Open() =>
		Model = new AppearanceViewModel(Host, Picker, Settings, Themes) { AppFolder = AppFolder, Download = new ThemeDownload(Web.Client) };

	public AppearanceViewModel Restart()
	{
		Model.Remember(Settings);

		return Open();
	}

	public Task Install(string zip)
	{
		Picker.Files.Enqueue(zip);

		return Model.InstallFileCommand.ExecuteAsync(null);
	}

	public string ZipOf(string id, string members = "", params (string Name, string Text)[] files) =>
		FileOf(id + ".zip", Zip.Of([ThemeText.Manifest(id, members, files), .. files]));

	public string FileOf(string name, byte[] content)
	{
		var path = Path.Combine(Folder.Outside, name);
		File.WriteAllBytes(path, content);

		return path;
	}

	public void Dispose()
	{
		Web.Dispose();
		Folder.Dispose();
	}
}
