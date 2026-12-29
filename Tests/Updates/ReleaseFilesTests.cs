using ZZMI_Hub.Core.Updates;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class ReleaseFilesTests : IDisposable
{
	private static readonly byte[] Content = [1];

	private readonly OwnerDesk _desk = new();

	public ReleaseFilesTests() => Assert.SkipWhen(OperatingSystem.IsWindows(), "The workflow drafts the release on Linux.");

	private string[] Listed => File.ReadAllLines(Path.Combine(_desk.Repository, OwnerDesk.FileList));

	public void Dispose() => _desk.Dispose();

	[Fact]
	public void Files_and_signatures_of_an_earlier_run_are_removed_from_the_draft()
	{
		string[] stale = ["ZZMI-Hub-GUI-linux-x64.old-build", UpdateManifest.FileName, UpdateManifest.SignatureName];
		foreach (var name in Listed.Concat(stale))
			_desk.Attach(name, Content);

		Assert.Equal(0, _desk.Run(OwnerDesk.RemoveStaleFiles, OwnerDesk.Tag).ExitCode);

		Assert.Equal(Listed.Order(), _desk.Attached.Select(file => file.Name).Order());
	}

	[Theory]
	[InlineData(0, "ZZMI-Hub-extra")]
	[InlineData(1)]
	public void The_workflow_stops_when_it_did_not_build_exactly_the_release_files(int missing, params string[] extra)
	{
		_desk.Make([.. Listed.Skip(missing).Concat(extra).Select(name => (name, Content))]);

		Assert.NotEqual(0, _desk.Run(OwnerDesk.ListFiles, _desk.Built).ExitCode);
	}

	[Theory]
	[InlineData(OwnerDesk.ListFiles)]
	[InlineData(OwnerDesk.CheckChecksums)]
	public void The_workflow_stops_when_a_file_was_swapped_between_its_jobs(string script)
	{
		_desk.Make([.. Listed.Select(name => (name, Content))]);
		Assert.Equal(0, _desk.Run(script, _desk.Built).ExitCode);
		File.WriteAllBytes(Path.Combine(_desk.Built, Listed[1]), [2]);

		var outcome = _desk.Run(script, _desk.Built);

		Assert.NotEqual(0, outcome.ExitCode);
		Assert.Contains($"{Listed[1]} is not the file that its job made", outcome.Errors);
	}
}
