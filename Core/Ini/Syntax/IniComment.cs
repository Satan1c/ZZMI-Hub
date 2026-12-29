namespace ZZMI_Hub.Core.Ini.Syntax;

public sealed class IniComment(string text) : IniNode
{
	public string Text { get; } = text;

	public override IniComment Clone(bool asNew = true) => new(Text) { Line = Line, Source = Source?.Clone(asNew) };

	public override string ToString() => ";" + Text;
}
