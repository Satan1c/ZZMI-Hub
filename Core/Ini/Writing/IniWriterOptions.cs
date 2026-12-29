namespace ZZMI_Hub.Core.Ini.Writing;

public sealed record IniWriterOptions
{
	public string? NewLine { get; init; }

	public bool TabIndent { get; init; }
}
