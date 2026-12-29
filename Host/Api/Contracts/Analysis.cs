using System.Text.Json.Serialization;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;

namespace ZZMI_Hub.Host.Api.Contracts;

public sealed record ApiAnalyzeRequest
{
	public string Path { get; set; } = "";

	public bool IncludeDisabled { get; set; }

	public IReadOnlyList<string>? Mods { get; set; }

	public bool Identify { get; set; } = true;

	public string? DataPath { get; set; }

	public bool Lint { get; set; } = true;

	[JsonIgnore]
	public int? Workers { get; set; }
}

public sealed record ApiDiagnostic(DiagnosticSeverity Severity, ApiMessage Message, int Line, string? Section, IReadOnlyList<int>? Lines = null)
{
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public IReadOnlyList<int>? Lines { get; set; } = Lines;
}

public sealed record ApiSection(string Name, IniSectionKind Kind, int Line);

public sealed record ApiResource(string Name, string? FileName, string? FullPath, bool Exists, int? Stride, string? Format);

public sealed record ApiBinding(string Slot, string Resource, string Section, int Line, IReadOnlyList<string> Conditions);

public sealed record ApiSetting(string Key, string Value, int Line);

public sealed record ApiDraw(DrawKind Kind, int Count, int Start, int BaseVertex, string? Object, string Section, IReadOnlyList<string> Conditions, int Line);

public sealed record ApiOverride(string Section, string? Hash, int? MatchFirstIndex, int? MatchIndexCount, IReadOnlyList<ApiBinding> Bindings, IReadOnlyList<ApiDraw> Draws, int Line,
	int HashLine = 0, int MatchFirstIndexLine = 0, int MatchIndexCountLine = 0)
{
	public IReadOnlyList<ApiSetting> Settings { get; init; } = [];
}

public sealed record ApiComponent(
	string Character, string Component, int Version, int LatestVersion, bool UpToDate, ApiMessage Status, IReadOnlyList<ApiMessage> Work, int? Lod = null);

public enum VariableScope
{
	Global,
	Local,
	Persist,
	Unknown,
}

public sealed record ApiVariable(
	string Name, VariableScope Scope, bool Locked, int Line, string? Namespace, IReadOnlyList<string> States, string? File = null, int FileLine = 0, bool Zzmi = false, bool Installed = false);

public sealed record ApiIniAnalysis(
	string Path,
	string? Namespace,
	IReadOnlyList<ApiDiagnostic> Diagnostics,
	IReadOnlyList<ApiSection> Sections,
	IReadOnlyList<ApiResource> Resources,
	IReadOnlyList<ApiOverride> Overrides,
	IReadOnlyList<ApiComponent>? Components,
	IReadOnlyList<ApiVariable> Variables,
	ApiMessage? Mixed = null);

public sealed record ApiAnalysisReport
{
	public ApiMessage? Error { get; init; }

	public IReadOnlyList<ApiMessage> Notes { get; init; } = [];

	public IReadOnlyList<ApiIniAnalysis> Mods { get; init; } = [];

	public static ApiAnalysisReport Failed(Message error) => new() { Error = ApiMessage.From(error) };
}
