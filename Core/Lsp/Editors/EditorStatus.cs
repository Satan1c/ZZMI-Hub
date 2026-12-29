namespace ZZMI_Hub.Core.Lsp.Editors;

public enum EditorSource
{
	None,
	Path,
	CustomFolder,
	Configuration,
}

public enum PieceKind
{
	Missing,
	Installed,
	Outdated,
	NotApplicable,
}

public readonly record struct PieceState(PieceKind Kind, string? Installed = null, string? Expected = null)
{
	public static readonly PieceState Missing = new(PieceKind.Missing);
	public static readonly PieceState NotApplicable = new(PieceKind.NotApplicable);

	public static PieceState Present(string? version) => new(PieceKind.Installed, version);

	public static PieceState Versioned(string installed, string? expected) =>
		expected is null || installed == expected ? Present(installed) : new(PieceKind.Outdated, installed, expected);
}

public sealed record EditorStatus(
	string Id, string Name, EditorSource Source, string? Cli, PieceState Client, PieceState Highlighting, string? CustomFolder = null)
{
	public bool Found => Source != EditorSource.None;

	public bool IsSetUp => Client.Kind is PieceKind.Installed or PieceKind.NotApplicable && Highlighting.Kind is PieceKind.Installed or PieceKind.NotApplicable;

	public static EditorStatus NotFound(string id, string name, string? customFolder = null) =>
		new(id, name, EditorSource.None, null, PieceState.Missing, PieceState.Missing, customFolder);
}
