using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Writing;

public sealed class IniWriter(IniWriterOptions options)
{
	private static readonly IIndentLayout Kept = new KeptLayout(isNewSection: false);
	private static readonly IIndentLayout New = new KeptLayout(isNewSection: true);
	private static readonly IIndentLayout Tabs = new TabLayout();

	public string Write(IniDocument document)
	{
		var lines = Lines(document);
		if (document.EndsWithNewLine)
			lines.Add("");

		return string.Join(options.NewLine ?? document.NewLine, lines);
	}

	public List<string> Lines(IniDocument document)
	{
		var output = new Output();

		WriteNodes(output, document.Preamble, "", Kept);

		IniSection? previous = null;
		foreach (var section in document.Sections)
		{
			WriteSection(output, section, previous);
			previous = section;
		}

		WriteNodes(output, document.Epilogue, "", Kept);

		return output.Lines;
	}

	private void WriteSection(Output output, IniSection section, IniSection? previous)
	{
		var layout = section.Source is null ? New : Kept;

		if (Separated(section, previous))
			output.Separate();

		WriteNodes(output, section.LeadingComments, "", layout);
		output.Line(layout.Line(section.Source, $"[{section.Name}]{section.HeaderSuffix}", ""));
		WriteNodes(output, section.Body, "", options.TabIndent ? Tabs : layout);
	}

	internal static bool Separated(IniSection section, IniSection? previous) =>
		section.Source is null || previous is { Source: null };

	private static void WriteNodes(Output output, IReadOnlyList<IniNode> nodes, string indent, IIndentLayout layout)
	{
		for (var i = 0; i < nodes.Count; i++)
		{
			var own = layout.Of(nodes, i, indent);

			if (nodes[i] is IniConditional block)
				WriteConditional(output, block, own, layout);
			else
				output.Line(layout.Line(nodes[i].Source, Text(nodes[i]), own));
		}
	}

	private static void WriteConditional(Output output, IniConditional block, string neighbour, IIndentLayout layout)
	{
		var indent = layout.OfBlock(block, neighbour);

		foreach (var branch in block.Branches)
		{
			var keyword = branch.Kind switch
			{
				BranchKind.If => "if " + branch.Condition?.Trim(),
				BranchKind.ElseIf => "elif " + branch.Condition?.Trim(),
				_ => "else",
			};

			output.Line(layout.Line(branch.Source, keyword, indent));
			WriteNodes(output, branch.Body, indent + "\t", layout);
		}

		output.Line(layout.Line(block.EndSource, "endif", indent));
	}

	private static string Text(IniNode node) => node switch
	{
		IniComment comment => ";" + comment.Text,
		IniEntry entry => Entry(entry),
		IniRawLine raw => raw.Text,
		_ => string.Empty,
	};

	private static string Entry(IniEntry entry)
	{
		var prefix = entry.Modifiers.Count == 0
			? entry.Key
			: string.Join(' ', entry.Modifiers) + " " + entry.Key;
		return entry.Value switch
		{
			null => prefix,
			"" => prefix + " =",
			_ => $"{prefix} = {entry.Value}",
		};
	}

	private sealed class Output
	{
		public List<string> Lines { get; } = [];

		public void Line(string text) => Lines.Add(text);

		public void Separate()
		{
			if (Lines.Count > 0 && !string.IsNullOrWhiteSpace(Lines[^1]))
				Line("");
		}
	}
}
