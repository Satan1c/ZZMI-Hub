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
	private static readonly string Workflow = File.ReadAllText(SourceTree.PathOf(".github/workflows/release.yml"));

	[Fact]
	public void The_app_looks_for_every_program_under_the_name_it_is_released_with()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows can find another bash than that of Git.");
		var released = LegRegex().Matches(Workflow).Select(leg => leg.Groups[1].Value).ToHashSet();

		Assert.Superset(new HashSet<string> { "win-x64", "linux-x64" }, released);
		Assert.All(released, runtime => Assert.Equal(ProgramAssets.For(runtime), NameInScripts(runtime)));
	}

	[Fact]
	public void The_owner_signs_exactly_the_files_that_the_workflow_builds()
	{
		var programs = ActiveLegRegex().Matches(Workflow).Select(leg => ProgramAssets.For(leg.Groups[1].Value));

		Assert.Equal(
			programs.Append(FixerDataStore.DefaultFileName).Append(ThemeDownload.StreetAsset).Order(StringComparer.Ordinal),
			File.ReadAllLines(SourceTree.PathOf(OwnerDesk.FileList)));
	}

	[Fact]
	public void The_job_that_drafts_the_release_logs_its_files() =>
		Assert.Matches($"(?s)\n    name: {OwnerDesk.PublishJob}\n.*{Regex.Escape(OwnerDesk.ListFiles)} dist\n.*gh release create \"\\$TAG\"", Workflow);

	[Fact]
	public void Every_leg_hands_its_checksums_to_the_release() =>
		Assert.All(ActiveLegRegex().Matches(Workflow).Select(leg => "files-" + leg.Groups[1].Value), files =>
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

	private static string NameInScripts(string runtime)
	{
		var start = new ProcessStartInfo("bash", ["-c", "source \"$0\" && app_asset \"$1\"", SourceTree.PathOf(OwnerDesk.Helpers), runtime])
		{
			RedirectStandardOutput = true,
		};
		using var process = Process.Start(start)!;

		return process.StandardOutput.ReadToEnd().Trim();
	}

	[GeneratedRegex(@"\brid: (\S+)")]
	private static partial Regex LegRegex();

	[GeneratedRegex(@"^ +rid: (\S+)$", RegexOptions.Multiline)]
	private static partial Regex ActiveLegRegex();
}
