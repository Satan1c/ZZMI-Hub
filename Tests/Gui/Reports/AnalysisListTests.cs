using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Analysis;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Reports;

[Trait("Area", "Gui")]
public sealed class AnalysisListTests
{
	[Fact]
	public void Mods_with_problems_come_first_and_the_rest_only_on_request()
	{
		var analysis = Analysis(
			SampleReports.Ini("Fine"),
			SampleReports.Ini("Advised", SampleReports.Problem(DiagnosticSeverity.Info, 1)),
			SampleReports.Ini("Broken", SampleReports.Problem(DiagnosticSeverity.Warning, 1)));
		Assert.Equal([SampleReports.NameOf("Broken")], analysis.Shown.Select(m => m.Name));

		analysis.ShowQuiet = true;

		Assert.Equal([SampleReports.NameOf("Broken"), SampleReports.NameOf("Fine"), SampleReports.NameOf("Advised")], analysis.Shown.Select(m => m.Name));
		Assert.Equal(2, analysis.QuietCount);
		Assert.Equal("Show the 2 .ini files with no problems", analysis.ShowQuietLabel);
	}

	[Fact]
	public void Several_unexpected_failures_ask_once_for_a_report()
	{
		var failure = SampleReports.Problem(DiagnosticSeverity.Error, 0, code: MessageCode.UnexpectedFailure);

		var analysis = Analysis(SampleReports.Ini("One", failure), SampleReports.Ini("Two", failure));

		Assert.Equal([Wording.Of(MessageCode.UnexpectedFailureHint)], analysis.Notes);
	}

	[Fact]
	public void The_worst_problem_comes_first_and_advice_is_kept_apart()
	{
		var mod = Mod(SampleReports.Ini("One",
			SampleReports.Problem(DiagnosticSeverity.Info, 1),
			SampleReports.Problem(DiagnosticSeverity.Warning, 2),
			SampleReports.Problem(DiagnosticSeverity.Error, 9)));

		Assert.Equal([9, 2], mod.Problems.SelectMany(p => p.Lines));
		Assert.Equal([1], mod.Suggestions.SelectMany(p => p.Lines));
	}

	[Fact]
	public void The_same_problem_of_one_section_is_one_row_and_of_two_sections_stays_two()
	{
		var mod = Mod(SampleReports.Ini("One",
			SampleReports.Problem(DiagnosticSeverity.Warning, 1, "Hair"),
			SampleReports.Problem(DiagnosticSeverity.Warning, 2, "Hair"),
			SampleReports.Problem(DiagnosticSeverity.Warning, 3, "Body")));

		Assert.Equal([("Hair", 2), ("Body", 1)], mod.Problems.Select(p => (p.Subject, p.Count)));
	}

	[Fact]
	public void The_search_finds_a_mod_by_a_problem_and_narrows_its_list()
	{
		var analysis = Analysis(
			SampleReports.Ini("One", SampleReports.Problem(DiagnosticSeverity.Warning, 1, "Hair"), SampleReports.Problem(DiagnosticSeverity.Warning, 2, "Body")),
			SampleReports.Ini("Two", SampleReports.Problem(DiagnosticSeverity.Warning, 1, "Legs")));

		analysis.Search = " hair ";

		Assert.Equal(["Hair"], Assert.Single(analysis.Shown).ShownProblems.Select(p => p.Subject));
	}

	[Fact]
	public void The_search_finds_a_mod_by_a_variable()
	{
		var analysis = Analysis(
			SampleReports.Ini("One", SampleReports.Problem(DiagnosticSeverity.Warning, 1)) with { Variables = [SampleReports.Variable("$hat", VariableScope.Global, 1)] },
			SampleReports.Ini("Two", SampleReports.Problem(DiagnosticSeverity.Warning, 1)));

		analysis.Search = "$hat";
		Assert.Equal([SampleReports.NameOf("One")], analysis.Shown.Select(m => m.Name));

		analysis.Search = "$shoes";
		Assert.True(analysis.NothingMatches);
	}

	[Fact]
	public void A_missing_file_needs_attention_and_is_listed_once()
	{
		var mod = Mod(SampleReports.Ini("One", new ApiDiagnostic(DiagnosticSeverity.Error, ApiMessage.From(Message.Of(MessageCode.FileNotFound, "Hair.buf")), 3, null)) with
		{
			Resources = [new ApiResource("ResourceHair", "Hair.buf", "/mods/One/Hair.buf", Exists: false, 8, null)],
		});

		Assert.True(mod.NeedsAttention);
		Assert.Equal(["ResourceHair"], mod.MissingFiles.Select(f => f.Name));
		Assert.Empty(mod.Problems);
	}

	[Fact]
	public void An_analysis_that_failed_shows_why()
	{
		var analysis = new AnalysisViewModel(ApiAnalysisReport.Failed(Message.Of(MessageCode.PathMissing, "/mods")), SampleReports.Root);

		Assert.StartsWith(Wording.Of(MessageCode.PathMissing, "/mods"), analysis.Error);
		Assert.Equal(analysis.Error, analysis.Summary);
	}

	private static AnalysisViewModel Analysis(params ApiIniAnalysis[] mods) => new(new ApiAnalysisReport { Mods = mods }, SampleReports.Root);

	private static IniAnalysisViewModel Mod(ApiIniAnalysis ini) => Analysis(ini).Mods.Single();
}
