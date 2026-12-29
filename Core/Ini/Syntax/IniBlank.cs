namespace ZZMI_Hub.Core.Ini.Syntax;

public sealed class IniBlank : IniNode
{
	public override IniBlank Clone(bool asNew = true) => new() { Line = Line, Source = Source?.Clone(asNew) };

	public override string ToString() => string.Empty;
}
