using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Writing;

internal sealed class KeptLayout(bool isNewSection) : IIndentLayout
{
	public string Of(IReadOnlyList<IniNode> nodes, int at, string indent) => InTabs(NeighbourIndent(nodes, at) ?? indent, indent);

	public string OfBlock(IniConditional block, string neighbour) => InTabs(block.Branches[0].Source?.Indent ?? neighbour, neighbour);

	public string Line(SourceLine? source, string text, string indent) => source switch
	{
		{ Untouched: true } when !isNewSection => source.Text,
		{ Edited: false } => InTabs(source.Indent, indent) + source.Text[source.Indent.Length..],
		not null => InTabs(source.Indent, indent) + text,
		_ => indent + text,
	};

	private static string InTabs(string indent, string nesting)
	{
		if (indent.All(c => c == '\t'))
			return indent;

		return nesting.Length > 0 ? nesting : "\t";
	}

	private static string? NeighbourIndent(IReadOnlyList<IniNode> nodes, int at)
	{
		if (nodes[at].Source is not null)
			return null;

		var order = Enumerable.Range(0, at).Reverse().Concat(Enumerable.Range(at + 1, nodes.Count - at - 1));
		return order.Select(i => nodes[i] switch
		{
			IniEntry entry => entry.Source?.Indent,
			IniConditional block => block.Branches[0].Source?.Indent,
			_ => null,
		}).FirstOrDefault(indent => indent is not null);
	}
}
