using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public enum FixMode
{
	Convert,
	Declare,
}

public static class FixModes
{
	public static readonly ToolOption Option = ToolOption.Choice(
		"mode", "Fix buffers by rewriting them, or by declaring their layout in the .ini (needs a recent XXMI)", "convert", "convert", "declare");

	public static FixMode From(ToolSettings settings) => Enum.Parse<FixMode>(settings.Choice(Option), ignoreCase: true);
}
