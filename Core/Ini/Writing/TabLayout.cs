using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Writing;

internal sealed class TabLayout : IIndentLayout
{
	public string Of(IReadOnlyList<IniNode> nodes, int at, string indent) => indent;

	public string OfBlock(IniConditional block, string neighbour) => neighbour;

	public string Line(SourceLine? source, string text, string indent)
	{
		var content = source is { Edited: false } ? source.Text.TrimStart() : text;

		return content.Length == 0 ? "" : indent + content;
	}
}
