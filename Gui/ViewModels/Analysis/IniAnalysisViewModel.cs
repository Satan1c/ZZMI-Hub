using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Analysis.Code;
using ZZMI_Hub.Gui.ViewModels.Analysis.Variables;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Analysis;

public sealed class IniAnalysisViewModel(ApiIniAnalysis ini, string root, Action<string>? reveal = null) : ObservableObject
{
	private string _search = "";
	private bool _expanded;
	private ColumnWidths? _columns;
	private VariableBudgets _budgets = VariableBudgets.Unbounded;
	private bool _compactValues = true;

	public string Name { get; } = Paths.Relative(root, ini.Path);

	public IniFolder Folder { get; } = new(ini.Path, reveal);

	public string? Namespace => ini.Namespace;

	public IReadOnlyList<ProblemViewModel> Problems { get; } = Listed(ini, advice: false);

	public IReadOnlyList<ProblemViewModel> Suggestions { get; } = Listed(ini, advice: true);

	public IReadOnlyList<ProblemViewModel> ShownProblems => Shown(Problems);

	public IReadOnlyList<ProblemViewModel> ShownSuggestions => Shown(Suggestions);

	public IReadOnlyList<string> Components { get; } = (ini.Components ?? []).Select(Describe).ToList();

	public string? Mixed { get; } = ini.Mixed is { } mixed ? Words.Sentence(mixed) : null;

	public IReadOnlyList<OverrideViewModel> Overrides { get; private set; } = [];

	public IReadOnlyList<VariableViewModel> Variables { get; private set; } = [];

	public IReadOnlyList<VariableGroup> VariableGroups { get; private set; } = [];

	public bool IsExpanded
	{
		get => _expanded;
		set
		{
			if (SetProperty(ref _expanded, value) && value)
				Load();
		}
	}

	public IReadOnlyList<ApiResource> MissingFiles { get; } = Missing(ini);

	public bool HasProblems => Problems.Count > 0;

	public bool HasSuggestions => Suggestions.Count > 0;

	public bool HasComponents => Components.Count > 0;

	public bool IsMixed => Mixed is not null;

	public bool HasVariables => ini.Variables.Count > 0;

	public bool HasOverrides => ini.Overrides.Count > 0;

	public bool HasMissingFiles => MissingFiles.Count > 0;

	public bool NeedsAttention => HasProblems || HasMissingFiles;

	public bool Matches(string search) =>
		Problems.Any(p => p.Matches(search)) || Suggestions.Any(p => p.Matches(search)) ||
		TextSearch.Matches(
			search, null,
			[
				Name, Namespace ?? "", .. Components,
				.. MissingFiles.Select(f => f.Name), .. ini.Variables.Select(v => v.Name), .. ini.Overrides.Select(o => o.Section),
			]);

	public void Filter(string search)
	{
		_search = search;
		OnPropertyChanged(nameof(ShownProblems));
		OnPropertyChanged(nameof(ShownSuggestions));
	}

	private static List<ProblemViewModel> Listed(ApiIniAnalysis ini, bool advice) =>
		ProblemViewModel.Collapsed(
			ini.Diagnostics
				.Where(d => d.Message.Code != (int)MessageCode.FileNotFound && IsAdvice(d) == advice)
				.OrderByDescending(d => d.Severity)
				.ThenBy(d => d.Line))
			.ToList();

	private static bool IsAdvice(ApiDiagnostic d) => d.Severity == DiagnosticSeverity.Info;

	private List<ProblemViewModel> Shown(IReadOnlyList<ProblemViewModel> all) =>
		all.Where(p => p.Matches(_search)).ToList() is { Count: > 0 } matching ? matching : [.. all];

	private static List<ApiResource> Missing(ApiIniAnalysis ini) =>
		ini.Resources.Where(r => r.FileName is not null && !r.Exists).ToList();

	private void Load()
	{
		if (Overrides.Count > 0)
			return;

		var missing = MissingFiles.ToDictionary(r => r.Name, r => r.FileName!, StringComparer.OrdinalIgnoreCase);
		var problems = OverrideCode.ByLine(ini.Diagnostics);
		var variables = ini.Variables.Select(v => new VariableViewModel(v, _compactValues)).ToList();
		var byName = variables.ToDictionary(v => v.Name, StringComparer.OrdinalIgnoreCase);

		Variables = variables;
		VariableGroups = Groups(variables);
		ApplyBudgets();
		Overrides = [.. ini.Overrides.Select(o => new OverrideViewModel(o, problems, missing, byName))];
		OnPropertyChanged(nameof(Variables));
		OnPropertyChanged(nameof(VariableGroups));
		OnPropertyChanged(nameof(Overrides));
	}

	private static List<VariableGroup> Groups(IReadOnlyList<VariableViewModel> variables)
	{
		List<VariableViewModel> global = [], local = [], external = [];
		foreach (var variable in variables)
		{
			var scope = variable.Variable.Scope;
			if (scope is VariableScope.Global or VariableScope.Persist && variable.Variable.Line > 0)
				global.Add(variable);
			else if (scope == VariableScope.Local)
				local.Add(variable);
			else
				external.Add(variable);
		}

		return [new VariableGroup("Global", global), new VariableGroup("Local", local), new VariableGroup("External", external)];
	}

	public bool CompactValues
	{
		get => _compactValues;
		set
		{
			if (!SetProperty(ref _compactValues, value))
				return;

			_columns = null;
			foreach (var row in VariableGroups.SelectMany(g => g.Rows))
				row.CompactValues = value;

			OnPropertyChanged(nameof(VariableColumns));
		}
	}

	public ColumnWidths VariableColumns => _columns ??= ini.Variables
		.Select(v => new VariableViewModel(v, _compactValues))
		.Aggregate(default(ColumnWidths), (widest, v) => new ColumnWidths(
			Math.Max(widest.Scope, v.Scope.Length),
			Math.Max(widest.States, v.States.Length),
			Math.Max(widest.Name, v.Name.Length),
			Math.Max(widest.Where, v.WhereFull.Length)));

	public void SetVariableBudgets(VariableBudgets budgets)
	{
		_budgets = budgets;
		ApplyBudgets();
	}

	private void ApplyBudgets()
	{
		foreach (var group in VariableGroups)
			foreach (var row in group.Rows)
				row.SetBudgets(_budgets);
	}

	private static string Describe(ApiComponent component)
	{
		var level = component.Lod is { } lod ? $" LoD{lod}" : "";
		var made = $"{component.Character}/{component.Component}{level}: {Words.Of(component.Status)}";
		return component.Work.Count > 0 ? $"{made}: {string.Join("; ", component.Work.Select(Words.Of))}" : made;
	}

	public string Counts => Paths.Join(
		HasProblems ? Plural.Count(Problems.Sum(p => p.Count), "problem", "problems") : null,
		HasSuggestions ? Plural.Count(Suggestions.Sum(p => p.Count), "suggestion", "suggestions") : null,
		HasMissingFiles ? Plural.Count(MissingFiles.Count, "missing file", "missing files") : null,
		Plural.Count(ini.Overrides.Count, "override", "overrides"));
}
