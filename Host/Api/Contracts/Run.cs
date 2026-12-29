using System.Text.Json.Serialization;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Host.Api.Contracts;

public sealed record ApiRunRequest
{
	public string Path { get; set; } = "";

	public IReadOnlyList<string> Tools { get; set; } = [];

	public IReadOnlyDictionary<string, string?> Settings { get; set; } = new Dictionary<string, string?>();

	public bool DryRun { get; set; }

	public bool Backup { get; set; } = true;

	public bool RefreshBackups { get; set; }

	public bool IncludeDisabled { get; set; }

	public IReadOnlyList<string>? Mods { get; set; }

	public string? DataPath { get; set; }
}

public sealed record ApiEntry(ReportLevel Level, string Step, ApiMessage Message, string? Subject = null, int Line = 0, IReadOnlyList<int>? Lines = null)
{
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public IReadOnlyList<int>? Lines { get; set; } = Lines;

	public static ApiEntry From(ReportEntry entry) =>
		new(entry.Level, entry.Step, ApiMessage.From(entry.Message), entry.Subject?.Name, entry.Subject?.Line ?? 0, entry.Subject?.Lines is { Count: > 0 } lines ? lines : null);
}

public sealed record ApiModReport(string Path, IReadOnlyList<ApiEntry> Entries);

public sealed record ApiRunReport
{
	public ApiMessage? Error { get; init; }

	public IReadOnlyList<ApiMessage> Notes { get; init; } = [];

	public bool ReadOnly { get; init; }

	public bool DryRun { get; init; }

	public IReadOnlyList<string> Written { get; init; } = [];

	public IReadOnlyList<string> BackedUp { get; init; } = [];

	public IReadOnlyList<ApiModReport> Mods { get; init; } = [];

	public static ApiRunReport Failed(Message error, IEnumerable<Message>? notes = null) =>
		new() { Error = ApiMessage.From(error), Notes = ApiMessage.From(notes ?? []) };

	public static ApiRunReport From(RunResult run) => run.Result is not { } result
		? Failed(run.Error!, run.Notes)
		: new()
		{
			Notes = ApiMessage.From(run.Notes),
			ReadOnly = run.ReadOnly,
			DryRun = result.DryRun,
			Written = result.Written,
			BackedUp = result.BackedUp,
			Mods = result.Mods.Select(m => new ApiModReport(m.IniPath, m.Report.Entries.Select(ApiEntry.From).ToList())).ToList(),
		};
}
