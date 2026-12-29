using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class StartedProgramTests : IDisposable
{
	private readonly TempFolder _folder = new();
	private readonly ProgramFiles _files;

	public StartedProgramTests()
	{
		_files = new ProgramFiles(Path.Combine(_folder.Path, "app"));
		foreach (var path in (string[])[_files.Program, _files.Download, _files.Old])
			File.WriteAllText(path, "");
	}

	public void Dispose() => _folder.Dispose();

	private IEnumerable<string> Left() => Directory.EnumerateFiles(_folder.Path).Where(path => path != _files.Lock);

	[Fact]
	public void A_start_deletes_what_earlier_updates_left()
	{
		StartedProgram.RemoveLeftovers(_files, update: null);

		Assert.Equal([_files.Program], Left());
	}

	[Fact]
	public void A_copy_started_during_an_update_neither_confirms_it_nor_deletes_the_old_program()
	{
		using var swap = ProgramSwap.Begin(_files);
		swap.Install();

		StartedProgram.Confirm(_files, update: null);
		StartedProgram.Confirm(_files, Guid.NewGuid().ToString("N"));
		StartedProgram.RemoveLeftovers(_files, update: null);

		Assert.True(File.Exists(swap.Starting));
		Assert.True(File.Exists(_files.Old));
	}

	[Fact]
	public void What_a_long_interrupted_update_left_is_deleted()
	{
		using (var swap = ProgramSwap.Begin(_files))
			swap.Install();
		File.SetLastWriteTimeUtc(_files.AllStarting().Single(), DateTime.UtcNow.AddDays(-1));

		StartedProgram.RemoveLeftovers(_files, update: null);

		Assert.Equal([_files.Program], Left());
	}

	[Fact]
	public void A_download_that_another_running_copy_is_writing_stays()
	{
		using (ProgramSwap.Begin(_files))
			StartedProgram.RemoveLeftovers(_files, update: null);

		Assert.True(File.Exists(_files.Download));
	}
}
