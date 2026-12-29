using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Gui.ViewModels.Analysis.Code;

public sealed record Note(string Text, DiagnosticSeverity Severity)
{
	public bool IsError => Severity == DiagnosticSeverity.Error;

	public bool IsWarning => Severity == DiagnosticSeverity.Warning;
}
