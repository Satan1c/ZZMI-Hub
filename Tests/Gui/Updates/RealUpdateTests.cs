using System.Diagnostics;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Updates;

[Trait("Area", "Gui")]
public sealed class RealUpdateTests : IDisposable
{
	private const string Repository = "me/hub";
	private const string Asset = "ZZMI-Hub-GUI-win-x64.exe";
	private const string Sample = "SampleProgram";
	private static readonly string Extension = OperatingSystem.IsWindows() ? ".exe" : "";
	private static readonly DateTime LongAgo = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	private readonly TempFolder _folder = new();
	private readonly FakeGitHub _github = new();
	private readonly ProgramFiles _files;
	private readonly ProcessHost _host;

	public RealUpdateTests()
	{
		foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory).Where(IsPartOfSample))
			File.Copy(file, Path.Combine(_folder.Path, Path.GetFileName(file)));

		_files = new ProgramFiles(Path.Combine(_folder.Path, "My hub" + Extension));
		File.Move(Path.Combine(_folder.Path, Sample + Extension), _files.Program);
		_github.PublishSigned(Repository, "1.0.1", (Asset, File.ReadAllBytes(_files.Program)));
		File.SetLastWriteTimeUtc(_files.Program, LongAgo);
		_host = new ProcessHost(_files.Program);
	}

	private bool IsOldProgram => File.GetLastWriteTimeUtc(_files.Program) == LongAgo;

	public void Dispose()
	{
		_host.Dispose();
		_folder.Dispose();
	}

	private static bool IsPartOfSample(string file) =>
		Path.GetFileName(file) is var name && (name.StartsWith(Sample, StringComparison.Ordinal) || name.StartsWith("ZZMI_Hub.Core.", StringComparison.Ordinal));

	private async Task<AppUpdateViewModel> Update()
	{
		var model = new AppUpdateViewModel
		{
			Releases = new AppReleases(_github.Client, keys: SigningKey.Known),
			Program = new RunningProgram(_files.Program, "win-x64", IsReleased: true),
			Repository = Repository,
			Version = "1.0.0",
			RestartHost = _host,
		};
		await model.CheckCommand.ExecuteAsync(null);
		await model.UpdateCommand.ExecuteAsync(null);

		return model;
	}

	private void AssertNothingLeft() =>
		Assert.All((string[])[_files.Old, _files.Download, .. _files.AllStarting()], path => Assert.False(File.Exists(path), path));

	[Fact]
	public async Task A_running_program_is_replaced_by_the_new_one_which_starts_and_tidies_up()
	{
		var model = await Update();

		Assert.Equal("", model.Note);
		Assert.Equal(["start", "hide", "quit"], _host.Calls);
		Assert.Equal(0, await _host.NewEnded());
		Assert.False(IsOldProgram);
		AssertNothingLeft();
	}

	[Fact]
	public async Task A_new_program_that_crashes_leaves_the_old_one_running_and_in_its_place()
	{
		File.WriteAllText(Path.Combine(_folder.Path, "crash"), "");

		var model = await Update();

		Assert.Contains("1.0.1 closed", model.Note);
		Assert.Equal(["start", "hide", "show"], _host.Calls);
		Assert.True(_host.OldRuns);
		Assert.True(IsOldProgram);
		AssertNothingLeft();
	}

	private sealed class ProcessHost : IRestartHost, IDisposable
	{
		private static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);

		private readonly Process _old;
		private Process? _new;

		public ProcessHost(string program)
		{
			_old = Launch(program, [], null);

			_old.StandardOutput.ReadLine();
		}

		public List<string> Calls { get; } = [];

		public bool OldRuns => !_old.HasExited;

		public void Save()
		{
		}

		public Func<bool> Start(string started, IReadOnlyList<string> args, string? update = null)
		{
			Calls.Add("start");
			_new = Launch(started, args, update);

			return () => _new.HasExited;
		}

		public void Hide() => Calls.Add("hide");

		public void Show() => Calls.Add("show");

		public void Quit()
		{
			Calls.Add("quit");
			_old.StandardInput.Close();
		}

		public async Task<int> NewEnded()
		{
			await _new!.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);

			return _new.ExitCode;
		}

		public void Dispose()
		{
			foreach (var process in (Process?[])[_old, _new])
			{
				process?.Kill();
				process?.WaitForExit();
				process?.Dispose();
			}
		}

		private static Process Launch(string path, IReadOnlyList<string> args, string? update) =>
			Process.Start(new ProcessStartInfo(path, args)
			{
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				Environment = { [RunningProgram.UpdateVariable] = update },
			})!;
	}
}
