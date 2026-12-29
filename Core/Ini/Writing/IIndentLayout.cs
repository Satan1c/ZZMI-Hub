using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Writing;

internal interface IIndentLayout
{
	string Of(IReadOnlyList<IniNode> nodes, int at, string indent);

	string OfBlock(IniConditional block, string neighbour);

	string Line(SourceLine? source, string text, string indent);
}
