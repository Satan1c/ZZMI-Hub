using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Limits;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

internal static class DrawCounts
{
	public static void Correct(LayoutRun run, ComponentSections component, IReadOnlyList<DrawFact> draws)
	{
		foreach (var draw in draws.Where(d => d.Line is not null && !d.IsSwapped))
		{
			var line = draw.Line!;
			if (MeshSize.Of(run, draw) is not { Measured: true, Vertices: { } vertices }
				|| CountArgument(line.Entry.ValueCode) is not var (start, length, old) || old == vertices)
				continue;

			line.Entry.ReplaceInValue(start, length, vertices.ToString());

			run.Edited(component, line.Section, MessageCode.ValueCorrected, "`draw`", old, vertices);
		}
	}

	private static (int Start, int Length, int Count)? CountArgument(string value)
	{
		var comma = value.IndexOf(',');
		var argument = comma < 0 ? value : value[..comma];
		var text = argument.Trim();

		return int.TryParse(text, out var count) ? (argument.Length - argument.TrimStart().Length, text.Length, count) : null;
	}
}
