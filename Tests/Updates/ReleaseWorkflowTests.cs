using System.Diagnostics;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Tests.Project;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed partial class ReleaseWorkflowTests
{
	private const string MacRuntime = "osx-arm64";
	private static readonly string[] Apps = ["gui", "cli", "native"];
	private static readonly string Workflow = File.ReadAllText(SourceTree.PathOf(".github/workflows/release.yml"));
	private static readonly string[] Runtimes = [.. LegRegex().Matches(Workflow).Select(leg => leg.Groups[1].Value)];

	[Theory]
	[InlineData("win-x64")]
	[InlineData("linux-x64")]
	public void The_app_looks_for_every_program_under_the_name_it_is_released_with(string runtime)
	{
		SkipWithoutBash();

		Assert.Contains(runtime, Runtimes);
		Assert.Equal(ProgramAssets.For(runtime), NameInScripts("gui", runtime));
	}

	// Outside a bundle, the program would otherwise replace itself with the archive.
	[Fact]
	public void The_program_on_macOS_does_not_look_for_the_archive_of_the_app()
	{
		SkipWithoutBash();

		Assert.Contains(MacRuntime, Runtimes);
		Assert.NotEqual(ProgramAssets.For(MacRuntime), NameInScripts("gui", MacRuntime));
	}

	[Fact]
	public void The_owner_signs_exactly_the_files_that_the_workflow_builds()
	{
		SkipWithoutBash();
		var programs = Runtimes.SelectMany(runtime => Apps.Select(app => NameInScripts(app, runtime)));

		Assert.Equal(
			programs.Append(FixerDataStore.DefaultFileName).Append(ThemeDownload.StreetAsset).Order(StringComparer.Ordinal),
			File.ReadAllLines(SourceTree.PathOf(OwnerDesk.FileList)));
	}

	[Fact]
	public void The_job_that_drafts_the_release_logs_its_files() =>
		Assert.Matches($"(?s)\n    name: {OwnerDesk.PublishJob}\n.*{Regex.Escape(OwnerDesk.ListFiles)} dist\n.*gh release create \"\\$TAG\"", Workflow);

	[Fact]
	public void Every_leg_hands_its_checksums_to_the_release() =>
		Assert.All(Runtimes.Select(runtime => "files-" + runtime), files =>
		{
			Assert.Contains($"      {files}: ${{{{ steps.checksums.outputs.{files} }}}}\n", Workflow);
			Assert.Contains($"            ${{{{ needs.build.outputs.{files} }}}}\n", Workflow);
		});

	[Fact]
	public void The_release_lists_the_checksum_of_every_file() =>
		Assert.Contains("release_checksums.sh dist $(ls dist)", Workflow);

	[Fact]
	public void The_workflow_only_drafts_a_release_because_the_owner_signs_it()
	{
		var commands = Workflow.Split('\n').Where(line => line.Contains("gh release create") || line.Contains("gh release edit"));

		Assert.All(commands, command => Assert.Matches(@" --draft( |$)", command.TrimEnd()));
	}

	private static void SkipWithoutBash() =>
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows can find another bash than that of Git.");

	private static string NameInScripts(string app, string runtime)
	{
		var start = new ProcessStartInfo("bash", ["-c", "source \"$0\" && app_asset \"$1\" \"$2\"", SourceTree.PathOf(OwnerDesk.Helpers), app, runtime])
		{
			RedirectStandardOutput = true,
		};
		using var process = Process.Start(start)!;

		return process.StandardOutput.ReadToEnd().Trim();
	}

	[GeneratedRegex(@"^ +rid: (\S+)$", RegexOptions.Multiline)]
	private static partial Regex LegRegex();
}
