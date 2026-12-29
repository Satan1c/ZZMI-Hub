using System.Diagnostics;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class ProgramSwapTests : IDisposable
{
	private const string OnlyWritable = "On Windows the hub locks only a file that it can write.";

	private readonly TempFolder _folder = new();
	private readonly ProgramFiles _files;

	public ProgramSwapTests()
	{
		_files = new ProgramFiles(Path.Combine(_folder.Path, "My hub.exe"));
		File.WriteAllText(_files.Program, "old");
	}

	public void Dispose() => _folder.Dispose();

	private IEnumerable<string?> Names() => Directory.EnumerateFileSystemEntries(_folder.Path)
		.Where(path => path != _files.Lock).Select(Path.GetFileName).Order(StringComparer.Ordinal);

	[Fact]
	public void The_new_program_takes_the_place_of_the_old_one_which_is_kept()
	{
		File.WriteAllText(_files.Old, "older");
		File.WriteAllText(_files.Download, "new");

		using var swap = ProgramSwap.Begin(_files);
		swap.Install();

		Assert.Equal(("new", "old"), (File.ReadAllText(_files.Program), File.ReadAllText(_files.Old)));
		Assert.Equal(["My hub.exe", "My hub.exe.old", Path.GetFileName(swap.Starting)], Names());
	}

	[Fact]
	public void The_new_program_may_be_started()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no permission to start a file.");
		File.WriteAllText(_files.Download, "new");

		using var swap = ProgramSwap.Begin(_files);
		swap.Install();

		Assert.True(OperatingSystem.IsWindows() || File.GetUnixFileMode(_files.Program).HasFlag(UnixFileMode.UserExecute));
	}

	[Fact]
	public void Putting_back_brings_the_old_program_to_its_place()
	{
		File.WriteAllText(_files.Download, "new");
		using var swap = ProgramSwap.Begin(_files);
		swap.Install();

		swap.PutBack();

		Assert.Equal("old", File.ReadAllText(_files.Program));
		Assert.Equal(["My hub.exe"], Names());
	}

	[Fact]
	public void The_old_program_returns_when_the_new_one_cannot_be_moved_into_place()
	{
		Directory.CreateDirectory(_files.Download);

		using var swap = ProgramSwap.Begin(_files);
		Assert.ThrowsAny<IOException>(swap.Install);

		Assert.Equal("old", File.ReadAllText(_files.Program));
		Assert.Equal(["My hub.exe", "My hub.exe.new"], Names());
	}

	[Fact]
	public void An_update_ends_with_the_process_that_began_it()
	{
		using var process = BeginInAnotherProcess();
		process.StandardOutput.ReadLine();
		var whileItRuns = Refusal();

		process.Kill();
		process.WaitForExit();

		Assert.Equal(MessageCode.UpdateInProgress, whileItRuns);
		ProgramSwap.Begin(_files).Dispose();
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_lock_file_of_another_user_still_lets_only_one_copy_update(bool lockedBefore)
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), OnlyWritable);
		File.WriteAllText(_files.Lock, "");
		if (!lockedBefore)
			CloseLockFile(UnixFileMode.UserRead);

		using (var process = BeginInAnotherProcess())
		{
			Assert.Equal("running", process.StandardOutput.ReadLine());
			if (lockedBefore)
				CloseLockFile(UnixFileMode.UserRead);

			Assert.Equal(MessageCode.UpdateInProgress, Refusal());
			process.StandardInput.Close();
			process.WaitForExit();
		}

		ProgramSwap.Begin(_files).Dispose();
	}

	[Fact]
	public void A_lock_file_that_cannot_be_opened_is_named()
	{
		Assert.SkipWhen(!OperatingSystem.IsWindows() && Environment.IsPrivilegedProcess, "Needs a file that permissions can close.");
		File.WriteAllText(_files.Lock, "");
		CloseLockFile(UnixFileMode.None);

		var refusal = Assert.Throws<MessageException>(() => ProgramSwap.Begin(_files)).Payload;

		Assert.Equal((MessageCode.UpdateLockUnusable, _files.Lock), (refusal.Code, refusal.Args[0]));
	}

	[Fact]
	public void No_update_begins_on_a_drive_that_does_not_lock_a_file_of_another_user()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), OnlyWritable);
		Assert.SkipWhen(Environment.IsPrivilegedProcess, "Needs a file that permissions can close.");
		File.WriteAllText(_files.Lock, "");
		CloseLockFile(UnixFileMode.UserRead);

		using var process = BeginInAnotherProcess(("DOTNET_SYSTEM_IO_DISABLEFILELOCKING", "true"));
		var problem = process.StandardError.ReadToEnd();
		process.WaitForExit();

		Assert.NotEqual(0, process.ExitCode);
		Assert.Contains(nameof(MessageCode.UpdateLockUnusable), problem);
	}

	private MessageCode? Refusal() => (Record.Exception(() => ProgramSwap.Begin(_files).Dispose()) as MessageException)?.Payload.Code;

	private void CloseLockFile(UnixFileMode mode)
	{
		if (OperatingSystem.IsWindows())
			File.SetAttributes(_files.Lock, FileAttributes.ReadOnly);
		else
			File.SetUnixFileMode(_files.Lock, mode);
	}

	private Process BeginInAnotherProcess(params (string Name, string Value)[] variables)
	{
		var sample = Path.Combine(AppContext.BaseDirectory, "SampleProgram" + (OperatingSystem.IsWindows() ? ".exe" : ""));
		var start = new ProcessStartInfo(sample, ["begin", _files.Program])
		{
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = variables.Length > 0,
		};

		foreach (var (name, value) in variables)
			start.Environment[name] = value;

		return Process.Start(start)!;
	}

	[Fact]
	public void No_update_begins_while_the_new_version_of_the_last_one_is_unconfirmed()
	{
		File.WriteAllText(_files.Download, "new");
		var last = ProgramSwap.Begin(_files);
		last.Install();
		last.Dispose();

		Assert.Equal(MessageCode.UpdateUnfinished, Assert.Throws<MessageException>(() => ProgramSwap.Begin(_files)).Payload.Code);
		Assert.Equal("old", File.ReadAllText(_files.Old));

		StartedProgram.Confirm(_files, last.Update);
		ProgramSwap.Begin(_files).Dispose();
	}

	[Fact]
	public void An_old_program_that_could_not_be_put_back_is_never_deleted()
	{
		File.WriteAllText(_files.Download, "new");
		using (var swap = ProgramSwap.Begin(_files))
		{
			swap.Install();
			File.Delete(_files.Program);
			Directory.CreateDirectory(_files.Program);
			Assert.Throws<MessageException>(swap.PutBack);
		}

		StartedProgram.RemoveLeftovers(_files, update: null);

		Assert.Equal("old", File.ReadAllText(_files.Old));
	}
}
