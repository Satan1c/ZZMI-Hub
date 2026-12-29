using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Pipeline;

public enum ReportLevel
{
	Detail,
	Info,
	Change,
	Warning,
	Error,
}

public sealed record ReportSubject(string Name, int Line = 0, IReadOnlyList<int> Lines = null!)
{
	public static ReportSubject Of(IniSection section) => new(section.Name, section.Line);

	public static ReportSubject Of(IniSection section, IniNode node) => new(section.Name, node.Line);

	public static ReportSubject Of(IniSection section, IEnumerable<int> lines) =>
		new(section.Name, section.Line, [.. lines.Distinct().OrderBy(x => x)]);
}

public sealed record ReportEntry(ReportLevel Level, string Step, Message Message, ReportSubject? Subject = null)
{
	public MessageCode Code => Message.Code;
}

public sealed class ModReport
{
	private readonly List<ReportEntry> _entries = [];

	public IReadOnlyList<ReportEntry> Entries => _entries;

	public bool HasChanges => _entries.Any(e => e.Level == ReportLevel.Change);

	public void Add(ReportEntry entry) => _entries.Add(entry);

	public void DemoteChanges()
	{
		for (var i = 0; i < _entries.Count; i++)
		{
			if (_entries[i].Level == ReportLevel.Change)
				_entries[i] = _entries[i] with { Level = ReportLevel.Detail };
		}
	}

	public void AddMissing(ReportEntry entry)
	{
		if (!_entries.Contains(entry))
			_entries.Add(entry);
	}

	public void Add(ReportLevel level, string step, Message message, ReportSubject? about = null) =>
		Add(new ReportEntry(level, step, message, about));

	public void Detail(string step, ReportSubject? about, MessageCode code, params object?[] args) =>
		Add(ReportLevel.Detail, step, Message.Of(code, args), about);

	public void Info(string step, ReportSubject? about, MessageCode code, params object?[] args) =>
		Add(ReportLevel.Info, step, Message.Of(code, args), about);

	public void Change(string step, ReportSubject? about, MessageCode code, params object?[] args) =>
		Add(ReportLevel.Change, step, Message.Of(code, args), about);

	public void Warning(string step, ReportSubject? about, MessageCode code, params object?[] args) =>
		AddMissing(new ReportEntry(ReportLevel.Warning, step, Message.Of(code, args), about));

	public void Error(string step, ReportSubject? about, MessageCode code, params object?[] args) =>
		AddMissing(new ReportEntry(ReportLevel.Error, step, Message.Of(code, args), about));
}
