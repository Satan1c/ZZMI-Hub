using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Analysis.Variables;

public sealed class VariableViewModel : ObservableObject
{
	private const int StatesRows = 3;

	private readonly ApiVariable _variable;
	private VariableBudgets _budgets = VariableBudgets.Unbounded;
	private bool _compact;
	private string _displayName;
	private string _displayWhere;

	public VariableViewModel(ApiVariable variable, bool compactValues = true)
	{
		_variable = variable;
		_compact = compactValues;
		_displayName = Name;
		_displayWhere = WhereFull;
	}

	public ApiVariable Variable => _variable;

	public string Name => _variable.Name;

	public string Scope => Paths.Join(ScopeWord, _variable.Locked ? "locked" : null);

	public string States => string.Join(", ", _compact ? ValueRanges.Compact(_variable.States) : _variable.States);

	public double StatesMaxWidth
	{
		get;
		private set => SetProperty(ref field, value);
	} = VariableBudgets.Unbounded.StatesWidth;

	public string? StatesTip => States.Length > (long)_budgets.States * StatesRows ? string.Join(", ", _variable.States) : null;

	public bool CompactValues
	{
		get => _compact;
		set
		{
			if (!SetProperty(ref _compact, value))
				return;

			OnPropertyChanged(nameof(States));
			OnPropertyChanged(nameof(StatesTip));
			OnPropertyChanged(nameof(Tip));
		}
	}

	public string WhereFull => Where(_variable);

	public string? NameTip => NameIsShortened ? Name : null;

	public string? WhereTip => WhereIsShortened ? WhereFull : null;

	public string DisplayName
	{
		get => _displayName;
		private set => SetProperty(ref _displayName, value);
	}

	public string DisplayWhere
	{
		get => _displayWhere;
		private set => SetProperty(ref _displayWhere, value);
	}

	public bool NameIsShortened => DisplayName != Name;

	public bool WhereIsShortened => DisplayWhere != WhereFull;

	public void SetBudgets(VariableBudgets budgets)
	{
		if (budgets.Equals(_budgets))
			return;

		_budgets = budgets;

		StatesMaxWidth = budgets.StatesWidth;
		DisplayName = Shorten.Of(Name, budgets.Name);
		DisplayWhere = Shorten.Of(WhereFull, budgets.Where);
		OnPropertyChanged(nameof(NameTip));
		OnPropertyChanged(nameof(WhereTip));
		OnPropertyChanged(nameof(StatesTip));
	}

	private string ScopeWord => _variable.Scope == VariableScope.Persist ? "persist" : _variable.Scope.ToString().ToLowerInvariant();

	public string Tip
	{
		get
		{
			var head = Paths.Join(Scope, _variable.Namespace is { } space ? $"from namespace {space}" : null);
			return States.Length > 0 ? $"{head}: {States}" : head;
		}
	}

	private static string Where(ApiVariable variable) => variable switch
	{
		{ Line: > 0 } => $"line {variable.Line}",
		{ Zzmi: true } => "ZZMI core",
		{ File: { } file } => $"{file}, line {variable.FileLine}",
		{ Scope: VariableScope.Unknown } => "not found",
		_ => "",
	};
}
