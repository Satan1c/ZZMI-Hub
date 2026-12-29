using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Analysis;

public sealed class ProblemViewModel
{
	private readonly ApiDiagnostic _diagnostic;
	private readonly int _count;
	private readonly IReadOnlyList<int> _lines;
	private readonly string[] _searched;

	public ProblemViewModel(ApiDiagnostic diagnostic, int count = 1, IReadOnlyList<int>? lines = null)
	{
		(_diagnostic, _count, _lines) = (diagnostic, count, lines ?? []);
		_searched = [MessagePlain, Subject, Location, .. Lines.Select(l => $"line {l}")];
	}

	public IReadOnlyList<int> Lines => Collapse.Lines(_lines, _diagnostic.Lines, _diagnostic.Line);

	public string Location => LinesWord.Of(Lines);

	public string Subject => _diagnostic.Section ?? "";

	public string Where => Paths.Join(Subject, Location);

	public string Message => Words.Of(_diagnostic.Message);

	public IReadOnlyList<TextSpan> Spans => MessageSpans.Of(Message);

	public string MessagePlain => MessageSpans.Plain(Message);

	public string Severity => _diagnostic.Severity.ToString().ToLowerInvariant();

	public int Code => _diagnostic.Message.Code;

	public bool IsWarning => _diagnostic.Severity == DiagnosticSeverity.Warning;

	public bool IsError => _diagnostic.Severity == DiagnosticSeverity.Error;

	public bool IsInfo => _diagnostic.Severity == DiagnosticSeverity.Info;

	public int Count => _count;

	public bool HasCount => Count > 1;

	public string CountTip => Collapse.CountTip(Lines);

	public bool Matches(string search) => TextSearch.Matches(search, Code, _searched);

	public static IReadOnlyList<ProblemViewModel> Collapsed(IEnumerable<ApiDiagnostic> diagnostics) =>
		Collapse.Of(diagnostics, Same, group => new ProblemViewModel(group[0], group.Count,
			Collapse.Merged(group.SelectMany(d => Collapse.Lines([], d.Lines, d.Line)), [])));

	private static bool Same(ApiDiagnostic first, ApiDiagnostic other) =>
		other.Severity == first.Severity
		&& other.Section == first.Section
		&& other.Message.Code == first.Message.Code
		&& other.Message.Args.SequenceEqual(first.Message.Args);
}
