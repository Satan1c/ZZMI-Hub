using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class Hub : IDisposable
{
	private readonly TempFolder _install = new();

	public Hub(params string[] tools)
	{
		SampleInstall.Write(_install.Path);
		Directory.CreateDirectory(Mods);
		Model = Open(new HubSettings { DataPath = Data, Tools = tools.Length > 0 ? [.. tools] : null });
	}

	public MainViewModel Model { get; }

	public FakePicker Picker { get; } = new();

	public Action<string> Reveal { get; set; } = _ => { };

	public string Mods => PathOf("Mods");

	public string Data => SampleInstall.DataOf(_install.Path, SampleData.Characters);

	public MainViewModel Open(HubSettings settings, AppearanceViewModel? look = null) => new MainViewModel(Picker, HubApi.Tools(), settings)
	{
		Appearance = look,
		PathSettleDelay = TimeSpan.Zero,
		Reveal = folder => Reveal(folder),
		PresetsFolder = PathOf("presets"),
	}.WithoutEditors(Picker);

	public string PathOf(params string[] parts) => Path.Combine([_install.Path, .. parts]);

	public string AddMod(params string[] parts) => SampleMod.Write(Path.Combine([Mods, .. parts]));

	public static string Disable(string ini)
	{
		var disabled = Path.Combine(Path.GetDirectoryName(ini)!, "DISABLED " + Path.GetFileName(ini));
		File.Move(ini, disabled);

		return disabled;
	}

	public async Task Choose(string path)
	{
		Model.Path = path;
		await Model.ResourcesRefresh;
	}

	public void Untick(string mod) => Model.Mods.Roots.Single(r => r.Name == mod).IsChecked = false;

	public void Dispose() => _install.Dispose();
}
