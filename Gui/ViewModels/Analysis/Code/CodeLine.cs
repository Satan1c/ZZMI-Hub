namespace ZZMI_Hub.Gui.ViewModels.Analysis.Code;

public sealed record CodeLine(int Number, IReadOnlyList<CodeSpan> Spans)
{
	public IReadOnlyList<Note> Notes { get; init; } = [];

	public string Gutter => Number > 0 ? Number.ToString() : "";

	public bool HasNotes => Notes.Count > 0;

	public bool IsError => Notes.Any(n => n.IsError);

	public bool IsWarning => !IsError && Notes.Any(n => n.IsWarning);
}
