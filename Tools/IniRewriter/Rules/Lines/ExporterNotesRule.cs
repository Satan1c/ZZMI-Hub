using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Lines;

public sealed class ExporterNotesRule : IIniRule
{
	private static readonly string[] Notes =
	[
		"Add slot check here to compatible with ZZMI if you manually add more",
	];

	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var ini = mod.Ini;
		var removed = Clean(ini.Preamble, atStart: true, atEnd: false) + Clean(ini.Epilogue, atStart: false, atEnd: true);

		foreach (var section in ini.Sections)
			removed += section.LeadingComments.RemoveAll(IsNote) + Clean(section.Body, atStart: false, atEnd: false);

		if (removed > 0)
			mod.IniEdited(step, null, MessageCode.ExporterNotesRemoved, removed);
	}

	private static int Clean(List<IniNode> nodes, bool atStart, bool atEnd)
	{
		var removed = 0;

		foreach (var branch in nodes.OfType<IniConditional>().SelectMany(b => b.Branches))
			removed += Clean(branch.Body, atStart: false, atEnd: false);

		for (var i = 0; i < nodes.Count;)
		{
			if (nodes[i] is not IniComment comment || !IsNote(comment))
			{
				i++;
				continue;
			}

			nodes.RemoveAt(i);
			DropStrayBlank(nodes, i, atStart, atEnd);
			removed++;
		}

		return removed;
	}

	private static void DropStrayBlank(List<IniNode> nodes, int at, bool atStart, bool atEnd)
	{
		var blankBefore = at == 0 ? atStart : nodes[at - 1] is IniBlank;

		if (blankBefore && at < nodes.Count && nodes[at] is IniBlank)
			nodes.RemoveAt(at);
		else if (atEnd && at == nodes.Count && at > 0 && nodes[at - 1] is IniBlank)
			nodes.RemoveAt(at - 1);
	}

	private static bool IsNote(IniComment comment) =>
		Notes.Any(note => comment.Text.TrimStart(' ', '\t').StartsWith(note, StringComparison.OrdinalIgnoreCase));
}
