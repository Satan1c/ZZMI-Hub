namespace ZZMI_Hub.Gui.ViewModels.Analysis.Variables;

public sealed record VariableGroup(string Title, IReadOnlyList<VariableViewModel> Rows);
