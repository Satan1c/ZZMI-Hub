namespace ZZMI_Hub.Core.Ini.Syntax;

public abstract class IniNode
{
	public int Line { get; set; }

	public SourceLine? Source { get; init; }

	protected void MarkEdited() => Source?.Touch();

	public abstract IniNode Clone(bool asNew = true);
}
