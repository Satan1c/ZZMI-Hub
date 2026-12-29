using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Results;

public sealed class EntryViewModel : ObservableObject
{
	private readonly ApiEntry _entry;
	private readonly int _count;
	private readonly IReadOnlyList<int> _lines;
	private readonly string[] _searched;

	public EntryViewModel(ApiEntry entry, int count = 1, IReadOnlyList<int>? lines = null)
	{
		(_entry, _count, _lines) = (entry, count, lines ?? []);
		_searched = [MessagePlain, Subject, Location, Step, .. Lines.Select(l => $"line {l}")];
	}

	public ReportLevel Level => _entry.Level;

	public string Step => _entry.Step;

	public string Sentence() => HasSubject || _entry.Line == 0 ? Words.Of(_entry.Message) : $"{Location}: {Words.Of(_entry.Message)}";

	public IReadOnlyList<TextSpan> Spans => MessageSpans.Of(Sentence());

	public string MessagePlain => MessageSpans.Plain(Sentence());

	public string Subject => _entry.Subject ?? "";

	public bool HasSubject => _entry.Subject is { Length: > 0 };

	public IReadOnlyList<int> Lines => Collapse.Lines(_lines, _entry.Lines, _entry.Line);

	public string Location => LinesWord.Of(Lines);

	public int Code => _entry.Message.Code;

	public int MessageRow => HasSubject ? 1 : 0;

	public bool IsChange => Level == ReportLevel.Change;

	public bool IsWarning => Level == ReportLevel.Warning;

	public bool IsError => Level == ReportLevel.Error;

	public bool IsDetail => Level == ReportLevel.Detail;

	public bool IsInfo => Level == ReportLevel.Info;

	public int Count => _count;

	public bool HasCount => Count > 1;

	public string CountTip => Collapse.CountTip(Lines);

	public bool Matches(string search) => TextSearch.Matches(search, Code, _searched);

	public static IReadOnlyList<EntryViewModel> Collapsed(IEnumerable<ApiEntry> entries) =>
		Collapse.Of(entries, Same, group => new EntryViewModel(group[0], group.Count,
			Collapse.Merged(group.SelectMany(e => e.Lines ?? []), group.Select(e => e.Line))));

	private static bool Same(ApiEntry first, ApiEntry other) =>
		other.Step == first.Step && other.Level == first.Level
		&& other.Subject == first.Subject
		&& other.Message.Code == first.Message.Code
		&& other.Message.Args.SequenceEqual(first.Message.Args);
}
