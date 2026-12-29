using System.Text;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class InterruptedRunTests : IDisposable
{
	private const string Mod = "a/mod.ini";
	private const string Buffer = "a/body.buf";
	private const string Created = "a/created.buf";
	private const string List = "a/zzmi-hub-backups.txt";

	private const string Entry = "entry of ";

	private static readonly string[] WriteOrder =
	[
		Entry + Created, Created,
		Entry + Buffer, Buffer + ".back", Buffer,
		Entry + Mod, Mod + ".back", Mod,
	];

	private static readonly string[] RestoreOrder = [Buffer, Mod, Created, List];
	private static readonly string[] RefreshOrder = [Mod + ".back", Entry + Mod, Mod, Buffer + ".back", Entry + Buffer, Entry + Created];

	private readonly OutdatedMods _mods = new(Mod);
	private readonly FileSet _original;
	private readonly Dictionary<string, DateTime> _written = [];
	private readonly Dictionary<string, DateTime> _writtenBefore;

	public InterruptedRunTests()
	{
		_mods.Write(Buffer, "old");
		_original = FilesWithTimes();
		_writtenBefore = new(_written);
	}

	public static TheoryData<int, bool> Writes => Cuts(WriteOrder);

	public static TheoryData<int, bool> Restores => Cuts(RestoreOrder);

	public static TheoryData<int, bool> Refreshes => Cuts(RefreshOrder);

	public void Dispose() => _mods.Dispose();

	[Theory]
	[MemberData(nameof(Writes))]
	public void After_a_run_that_was_cut_off_the_originals_come_back(int steps, bool runAgain)
	{
		Run();
		var finished = FilesWithTimes();
		Reset(_original, _writtenBefore);

		foreach (var file in WriteOrder.Take(steps))
			Apply(file, finished);

		AssertComesBack(runAgain, finished);
	}

	[Theory]
	[MemberData(nameof(Restores))]
	public void After_a_restore_that_was_cut_off_the_originals_come_back(int steps, bool runAgain)
	{
		Run();
		var finished = _mods.Files();

		foreach (var file in RestoreOrder.Take(steps))
		{
			if (_original.ContainsKey(file))
				File.Move(_mods.PathOf(file + ".back"), _mods.PathOf(file), overwrite: true);
			else
				File.Delete(_mods.PathOf(file));
		}

		AssertComesBack(runAgain, finished);
	}

	[Theory]
	[MemberData(nameof(Refreshes))]
	public void After_a_refresh_that_was_cut_off_no_file_is_lost_and_a_new_refresh_completes_it(int steps, bool runAgain)
	{
		Run();
		var refreshed = FilesWithTimes();
		new StepRun(_mods).Then("a", StepActions.Edit).Commit(new CommitOptions { RefreshBackups = true });
		var finished = FilesWithTimes();
		Reset(refreshed, _written);

		foreach (var file in RefreshOrder.Take(steps))
			Apply(file, finished);

		Assert.Contains(refreshed.Without(IsBackup)[Mod], new[] { Bytes(Mod), Bytes(Mod + ".back") });
		if (!runAgain)
			return;

		var before = _mods.Files().Without(IsBackup);
		new StepRun(_mods).Then("a", StepActions.Edit).Commit(new CommitOptions { RefreshBackups = true });
		Restore();
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void After_a_stop_at_the_change_of_a_created_file_it_still_goes(bool changed)
	{
		Run();
		var first = FilesWithTimes();
		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf(Created), "changed")).Commit();

		if (!changed)
			Apply(Created, first);

		Restore();
		FileSet.AssertEqual(_original, _mods.Files());
	}

	[Fact]
	public void Created_files_are_written_before_the_files_that_name_them()
	{
		new StepRun(_mods)
			.Then("a", StepActions.Edit)
			.Then("a", StepActions.Write(_mods.PathOf("a/z-created.buf"), "new"))
			.Commit();

		Assert.True(File.GetLastWriteTimeUtc(_mods.PathOf("a/z-created.buf")) <= File.GetLastWriteTimeUtc(_mods.PathOf(Mod)));
	}

	private static TheoryData<int, bool> Cuts(string[] order)
	{
		var cuts = new TheoryData<int, bool>();
		for (var steps = 0; steps <= order.Length; steps++)
		{
			cuts.Add(steps, false);
			cuts.Add(steps, true);
		}

		return cuts;
	}

	private void AssertComesBack(bool runAgain, FileSet finished)
	{
		if (runAgain)
		{
			Run();
			FileSet.AssertEqual(finished.Without(IsBackup), _mods.Files().Without(IsBackup));
		}

		Assert.Equal(0, Restore().ExitCode);
		FileSet.AssertEqual(_original, _mods.Files());
	}

	private void Run() =>
		new StepRun(_mods)
			.Then("a", StepActions.Write(_mods.PathOf(Buffer), "new"))
			.Then("a", StepActions.Write(_mods.PathOf(Created), "new"))
			.Then("a", mod =>
			{
				if (!_mods.Read(Mod).Contains(StepActions.EditMark, StringComparison.Ordinal))
					StepActions.Edit(mod);
			})
			.Commit();

	private RunOutcome Restore() => HubProgram.Run("restore", _mods.Folder);

	private FileSet FilesWithTimes()
	{
		var files = _mods.Files();
		foreach (var file in files.Keys)
			_written[file] = File.GetLastWriteTimeUtc(_mods.PathOf(file));

		return files;
	}

	private void Reset(FileSet files, Dictionary<string, DateTime> written)
	{
		Directory.Delete(_mods.Folder, recursive: true);
		files.Write(_mods.Folder);

		foreach (var file in files.Keys.Where(written.ContainsKey))
			File.SetLastWriteTimeUtc(_mods.PathOf(file), written[file]);
	}

	private void Apply(string file, FileSet finished)
	{
		if (file.StartsWith(Entry, StringComparison.Ordinal))
		{
			ApplyEntry(Path.GetFileName(file), Encoding.UTF8.GetString(finished[List]).Split('\n'));
			return;
		}

		File.Delete(_mods.PathOf(file));

		if (file.EndsWith(".back", StringComparison.Ordinal) && finished.ContainsKey(file))
			HardLink.Create(_mods.PathOf(file), _mods.PathOf(file[..^".back".Length]));
		else if (finished.TryGetValue(file, out var content))
		{
			File.WriteAllBytes(_mods.PathOf(file), content);
			File.SetLastWriteTimeUtc(_mods.PathOf(file), _written[file]);
		}
	}

	private void ApplyEntry(string name, string[] finished)
	{
		var others = _mods.Files().ContainsKey(List) ? File.ReadAllLines(_mods.PathOf(List)).SkipLast(1).Where(line => !IsOf(line)) : [];

		_mods.Write(List, string.Join('\n', [.. others, .. finished.Where(IsOf), "end", ""]));

		bool IsOf(string line) => line.TrimEnd('\r').EndsWith(' ' + name, StringComparison.Ordinal);
	}

	private byte[] Bytes(string file) => _mods.Files().GetValueOrDefault(file) ?? [];

	private static bool IsBackup(string path) => path.EndsWith(".back", StringComparison.Ordinal) || path == List;
}
