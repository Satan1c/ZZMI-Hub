using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Summaries;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Results;

public sealed partial class RunReportViewModel : ObservableObject
{
	private static readonly ReportLevel[] LevelOrder = [ReportLevel.Error, ReportLevel.Warning, ReportLevel.Change, ReportLevel.Info, ReportLevel.Detail];

	private readonly ApiRunReport _report;
	private readonly string _root;

	public RunReportViewModel(ApiRunReport report, string root, Action<string>? reveal = null, IReadOnlyList<string>? notRun = null)
	{
		(_report, _root, NotRun) = (report, root, notRun ?? []);
		var (rows, others) = SummaryRows.Split(report.Notes, compact: true);
		Rows = rows;
		var hint = Words.FailureHint(report.Mods.SelectMany(m => m.Entries).Select(e => e.Message));
		Notes = [.. others.Concat(hint).Select(Words.Sentence)];
		Mods = [.. report.Mods.AsParallel().AsOrdered().Select(m => new ModReportViewModel(m, root, reveal))];
		Levels =
		[
			.. LevelOrder.Select(level => new LevelFilterViewModel(level, Mods.Sum(m => m.Count(level)), Refilter)),
		];
		ShowMods();
	}

	public string? Error => _report.Error is { } error ? error.SentenceWithHint() : null;

	public IReadOnlyList<SummaryRow> Rows { get; }

	public IReadOnlyList<string> Notes { get; }

	public IReadOnlyList<ModReportViewModel> Mods { get; }

	public IReadOnlyList<string> NotRun { get; }

	public IReadOnlyList<LevelFilterViewModel> Levels { get; }

	[ObservableProperty]
	public partial bool ShowQuiet { get; set; }

	[ObservableProperty]
	public partial string Search { get; set; } = "";

	public IReadOnlyList<ModReportViewModel> Shown { get; private set; }

	public ReportRows ShownRows { get; private set; }

	public bool NothingMatches => Shown.Count == 0 && (Search.Trim().Length > 0 || Levels.Any(l => !l.IsOn));

	public int QuietCount => Mods.Count(m => m.IsQuiet);

	public string ShowQuietLabel => $"Show the {Words.IniFiles(QuietCount)} with nothing to do";

	public string Summary => _report switch
	{
		{ Error: { } error } => error.SentenceWithHint(),
		{ ReadOnly: true } => Say(MessageCode.RunChecked, Mods.Count, Mods.Sum(m => m.Warnings), Mods.Sum(m => m.Errors)),
		{ DryRun: true } => Say(MessageCode.RunDryRun, _report.Written.Count),
		{ Written.Count: 0 } when Mods.Any(m => m.Errors > 0) => Say(MessageCode.RunChecked, Mods.Count, Mods.Sum(m => m.Warnings), Mods.Sum(m => m.Errors)),
		{ Written.Count: 0 } => Say(MessageCode.NothingToDo, _root),
		{ BackedUp.Count: > 0 } => Say(MessageCode.RunWrittenBacked, _report.Written.Count, _report.BackedUp.Count),
		_ => Say(MessageCode.RunWritten, _report.Written.Count),
	};

	private static string Say(MessageCode code, params object[] args) => Message.Of(code, args).Sentence();

	public void KeepFiltersOf(RunReportViewModel? previous)
	{
		if (previous is null)
			return;

		ShowQuiet = previous.ShowQuiet;
		Search = previous.Search;
		foreach (var level in Levels)
			level.IsOn = previous.Levels.FirstOrDefault(l => l.Level == level.Level)?.IsOn ?? true;
	}

	partial void OnShowQuietChanged(bool value) => ShowMods();

	partial void OnSearchChanged(string value) => Refilter();

	private void Refilter()
	{
		var search = Search.Trim();
		var shown = Levels.Where(l => l.IsOn).Select(l => l.Level).ToHashSet();
		foreach (var mod in Mods)
			mod.Filter(entry => shown.Contains(entry.Level) && entry.Matches(search));

		ShowMods();
	}

	[MemberNotNull(nameof(Shown), nameof(ShownRows))]
	private void ShowMods()
	{
		Shown = [.. Mods.Where(m => (ShowQuiet || !m.IsQuiet) && (m.ShownEntries.Count > 0 || m.Entries.Count == 0))];
		ShownRows = new ReportRows(Shown);

		OnPropertyChanged(nameof(Shown));
		OnPropertyChanged(nameof(ShownRows));
		OnPropertyChanged(nameof(NothingMatches));
	}
}
