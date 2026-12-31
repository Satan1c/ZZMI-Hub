using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Analysis.Variables;
using ZZMI_Hub.Gui.ViewModels.Summaries;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Analysis;

public sealed partial class AnalysisViewModel : ObservableObject
{
	private readonly ApiAnalysisReport _report;

	public AnalysisViewModel(ApiAnalysisReport report, string root, Action<string>? reveal = null, IReadOnlyList<string>? notAnalysed = null)
	{
		(_report, NotAnalysed) = (report, notAnalysed ?? []);
		var (rows, others) = SummaryRows.Split(report.Notes, compact: true);
		Rows = rows;
		var hint = Words.FailureHint(report.Mods.SelectMany(m => m.Diagnostics).Select(d => d.Message));
		Notes = [.. others.Concat(hint).Select(Words.Sentence)];
		Mods =
			[.. report.Mods.Select(m => new IniAnalysisViewModel(m, root, reveal)).OrderByDescending(m => m.NeedsAttention)];
		ShowMods();
	}

	public string? Error => _report.Error is { } error ? error.SentenceWithHint() : null;

	public IReadOnlyList<SummaryRow> Rows { get; }

	public IReadOnlyList<string> Notes { get; }

	public IReadOnlyList<IniAnalysisViewModel> Mods { get; }

	public IReadOnlyList<string> NotAnalysed { get; }

	[ObservableProperty]
	public partial bool ShowQuiet { get; set; }

	[ObservableProperty]
	public partial string Search { get; set; } = "";

	public bool CompactValues
	{
		get;
		set
		{
			if (field == value)
				return;

			foreach (var analysis in Mods)
				analysis.CompactValues = value;

			field = value;
			OnPropertyChanged();
		}
	} = true;

	public IReadOnlyList<IniAnalysisViewModel> Shown { get; private set; }

	public bool NothingMatches => Shown.Count == 0 && Search.Trim().Length > 0;

	public int QuietCount => Mods.Count(m => !m.NeedsAttention);

	public string ShowQuietLabel => $"Show the {Words.IniFiles(QuietCount)} with no problems";

	partial void OnShowQuietChanged(bool value) => ShowMods();

	partial void OnSearchChanged(string value)
	{
		foreach (var mod in Mods)
			mod.Filter(value.Trim());

		ShowMods();
	}

	[MemberNotNull(nameof(Shown))]
	private void ShowMods()
	{
		var search = Search.Trim();
		Shown = [.. Mods.Where(m => (ShowQuiet || m.NeedsAttention) && m.Matches(search))];

		OnPropertyChanged(nameof(Shown));
		OnPropertyChanged(nameof(NothingMatches));
	}

	public string Summary => Error ?? Message.Of(
		MessageCode.AnalysisSummary,
		Mods.Count,
		Mods.Sum(m => m.Problems.Sum(p => p.Count)),
		Mods.Sum(m => m.MissingFiles.Count),
		Mods.Sum(m => m.Suggestions.Sum(p => p.Count))).Sentence();

	public void SetVariableBudgets(VariableBudgets budgets)
	{
		foreach (var analysis in Mods)
			analysis.SetVariableBudgets(budgets);
	}
}
