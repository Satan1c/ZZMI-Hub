namespace ZZMI_Hub.Core.Lsp.Editors;

internal sealed record EditorLocation(string? Cli, EditorSource Source)
{
	public static readonly EditorLocation None = new(null, EditorSource.None);

	public static EditorLocation OnPath(string? cli) => cli is null ? None : new(cli, EditorSource.Path);
}
