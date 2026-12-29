using ZZMI_Hub.Core.Git;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Data.Assets;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class GitTests : IDisposable
{
	private readonly TempFolder _output = new();
	private readonly LocalRepository _assets = new LocalRepository()
		.Write(DataGenerator.FileOf("Rhea"), DumpedComponent.HashJson(new DumpedComponent("Hair", 1)))
		.Commit("2024-01-10");

	public void Dispose()
	{
		_assets.Dispose();
		_output.Dispose();
	}

	[Fact]
	public void The_repository_of_the_caller_is_not_used() =>
		Assert.Equal(0, GenerateWith("GIT_DIR", Path.Combine(_output.Path, "missing")).ExitCode);

	[Fact]
	public void A_computer_without_git_is_told_so()
	{
		var run = GenerateWith("PATH", _output.Path);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("git", run.Output + run.Errors);
	}

	[Fact]
	public void Git_never_waits_for_an_answer()
	{
		var start = GitProcess.StartInfo(["status"]);

		Assert.True(start.RedirectStandardInput);
		Assert.Equal("0", start.Environment["GIT_TERMINAL_PROMPT"]);
		Assert.Equal("never", start.Environment["GCM_INTERACTIVE"]);
		Assert.Equal(("", ""), (start.Environment["GIT_ASKPASS"], start.Environment["SSH_ASKPASS"]));
	}

	private RunOutcome GenerateWith(string variable, string value) =>
		new HubProcess { Variables = { [variable] = value } }
			.Run("gen-data", "--local", _assets.Import(), "--no-lods", "-o", Path.Combine(_output.Path, "data.bin"));
}
