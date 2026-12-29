namespace ZZMI_Hub.Core.Mods.Tools;

public enum ToolOptionKind
{
	Flag,
	Choice,
	Text,
	Resource,
	Layout,
	Mapping,
}

public enum BufferKind
{
	Any,
	Position,
	Texcoord,
	Blend,
}

public enum LayoutFill
{
	None,
	Source,
	Target,
}

public sealed record ToolOption(string Name, string Description, ToolOptionKind Kind = ToolOptionKind.Flag, string? Default = null, IReadOnlyList<string>? Choices = null)
{
	public string? Requires { get; init; }

	public BufferKind Buffer { get; init; }

	public LayoutFill Fill { get; init; }

	public static bool IsSwitchOf(ToolOptionKind kind, IReadOnlyList<string>? choices) =>
		kind == ToolOptionKind.Choice && choices is ["on", "off"] or ["off", "on"];

	public static ToolOption Choice(string name, string description, string fallback, params string[] choices) =>
		new(name, description, ToolOptionKind.Choice, fallback, choices);
}
