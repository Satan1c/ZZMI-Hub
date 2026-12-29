namespace ZZMI_Hub.Gui.Themes.Tokens;

public sealed record ThemeToken(string Module, string Name, TokenKind Kind, string Default, string Group, string Description)
{
	public string Key => $"{Module}.{Name}";

	public double Min { get; init; } = double.MinValue;

	public double Max { get; init; } = double.MaxValue;

	public IReadOnlyList<string> Choices { get; init; } = [];

	public bool Optional { get; init; }
}
