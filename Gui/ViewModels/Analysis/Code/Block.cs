namespace ZZMI_Hub.Gui.ViewModels.Analysis.Code;

public sealed record Block(string Gutter, IReadOnlyList<CodeSpan> Spans, bool IsError, bool IsWarning, string? Tip = null)
{
	public static IReadOnlyList<Block> Of(IEnumerable<CodeLine> lines)
	{
		List<Block> blocks = [];
		List<CodeLine> clean = [];

		foreach (var line in lines)
		{
			if (!line.HasNotes)
			{
				clean.Add(line);
				continue;
			}

			Flush(blocks, clean);
			blocks.Add(Join([line]));
		}

		Flush(blocks, clean);
		return blocks;
	}

	private static void Flush(List<Block> blocks, List<CodeLine> clean)
	{
		if (clean.Count == 0)
			return;

		blocks.Add(Join(clean));
		clean.Clear();
	}

	private static Block Join(IReadOnlyList<CodeLine> lines)
	{
		var hasNotes = lines.Any(l => l.HasNotes);

		return new Block(
			string.Join("\n", lines.Select(l => l.Gutter)),
			[.. lines.SelectMany((line, i) => i == 0 ? line.Spans : [new CodeSpan("\n", Role.Plain), .. line.Spans])],
			lines.Any(l => l.IsError),
			lines.Any(l => l.IsWarning),
			hasNotes ? string.Join("\n", lines.SelectMany(l => l.Notes).Select(n => n.Text)) : null);
	}
}
