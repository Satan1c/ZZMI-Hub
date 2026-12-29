using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Results;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class SampleReports
{
	public const string Root = "/mods";

	public static ApiEntry Entry(ReportLevel level, MessageCode code = MessageCode.NoTools, int line = 0, string? subject = null, string step = "fix") =>
		new(level, step, ApiMessage.From(Message.Of(code)), subject, line);

	public static ApiModReport Mod(string name, params ApiEntry[] entries) => new($"{Root}/{name}/mod.ini", entries);

	public static string NameOf(string mod) => Path.Combine(mod, "mod.ini");

	public static RunReportViewModel Run(params ApiModReport[] mods) => new(new ApiRunReport { Mods = mods }, Root);

	public static ApiDiagnostic Problem(DiagnosticSeverity severity, int line, string? section = null, MessageCode code = MessageCode.NoTools) =>
		new(severity, ApiMessage.From(Message.Of(code)), line, section);

	public static ApiIniAnalysis Ini(string name, params ApiDiagnostic[] problems) =>
		new($"{Root}/{name}/mod.ini", null, problems, [], [], [], null, []);

	public static ApiVariable Variable(string name, VariableScope scope, int line, params string[] states) =>
		new(name, scope, false, line, null, states);
}
