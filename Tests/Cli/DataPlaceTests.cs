using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class DataPlaceTests : IDisposable
{
	private readonly OutdatedMods _mods = new("mod.ini");
	private readonly TempFolder _current = new();
	private readonly TempFolder _home = new();

	public void Dispose()
	{
		_home.Dispose();
		_current.Dispose();
		_mods.Dispose();
	}

	[Fact]
	public void Data_beside_the_program_is_used()
	{
		using var program = new TempFolder();
		foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory, "ZZMI*"))
			File.Copy(file, Path.Combine(program.Path, Path.GetFileName(file)));
		PutData(program.Path);

		Update(program.Path);

		Assert.True(_mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Data_the_desktop_app_downloaded_is_used()
	{
		PutData(Path.Combine(_home.Path, "data"));

		Update();

		Assert.True(_mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Data_in_the_current_folder_comes_first()
	{
		PutData(_current.Path);
		Directory.CreateDirectory(Path.Combine(_home.Path, "data"));
		File.WriteAllText(Path.Combine(_home.Path, "data", FixerDataStore.DefaultFileName), "damaged");

		Update();

		Assert.True(_mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void Without_data_anywhere_the_missing_file_is_named()
	{
		var run = Update();

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(FixerDataStore.DefaultFileName, run.Output);
	}

	private void PutData(string folder)
	{
		Directory.CreateDirectory(folder);
		File.Copy(_mods.Data, Path.Combine(folder, FixerDataStore.DebugFileName));
	}

	private RunOutcome Update(string? program = null) => new HubProcess
	{
		ProgramFolder = program ?? AppContext.BaseDirectory,
		Folder = _current.Path,
		Home = _home.Path,
	}.Run("hash", _mods.Folder);
}
