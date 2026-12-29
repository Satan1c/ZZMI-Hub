using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli.Native;

[Trait("Area", "Cli")]
[Collection(OwnHome.Collection)]
public sealed class KeptStateTests : IDisposable
{
	private static readonly string[] OwnPreset = ["mine"];

	private readonly OwnHome _home = new();
	private readonly OutdatedMods _mods = new("mod.ini");

	private string EmptyData => SampleInstall.DataOf(_mods.Install, SampleData.Empty);

	public void Dispose()
	{
		_mods.Dispose();
		_home.Dispose();
	}

	[Fact]
	public void Another_data_file_is_used_in_the_next_run()
	{
		var other = EmptyData;
		File.SetLastWriteTimeUtc(other, File.GetLastWriteTimeUtc(_mods.Data));

		Assert.Contains("Vega", InfoWith(_mods.Data));
		Assert.DoesNotContain("Vega", InfoWith(other));
	}

	[Fact]
	public void A_data_file_that_was_replaced_is_read_again()
	{
		var written = File.GetLastWriteTimeUtc(_mods.Data);
		Assert.Contains("Vega", InfoWith(_mods.Data));

		File.Copy(EmptyData, _mods.Data, overwrite: true);
		File.SetLastWriteTimeUtc(_mods.Data, written.AddMinutes(1));

		Assert.DoesNotContain("Vega", InfoWith(_mods.Data));
	}

	[Fact]
	public void A_preset_brings_its_settings_along()
	{
		new HubProcess { Home = _home.Path }.Run("presets", "save", "mine", "texcoord", "--set", "mode=sideways");

		var report = NativeLibrary.Call("zzmi_run", new { path = _mods.Folder, tools = OwnPreset, dataPath = _mods.Data });

		Assert.Equal((int)MessageCode.OptionNotAChoice, (int)report["error"]!["code"]!);
	}

	private string InfoWith(string data) => HubProgram.Run("info", _mods.Folder, "--data", data).Output;
}
