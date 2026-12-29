using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Ini;

public enum DiagnosticSeverity
{
	Info,
	Warning,
	Error,
}

public readonly record struct IniDiagnostic(DiagnosticSeverity Severity, Message Message, int Line = 0, string? Section = null)
{
	public MessageCode Code => Message.Code;
}
