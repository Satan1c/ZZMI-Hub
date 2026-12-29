using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal sealed record NotedBlock(IniSection Section, List<IniNode> Nodes);

internal static class NotedBlocks
{
	public static List<List<IniNode>> Holders(IniDocument ini) =>
		ini.Sections.Select(s => s.Body).Prepend(ini.Preamble).Append(ini.Epilogue).ToList();

	public static IniSection? Owner(IniDocument ini, List<IniNode> holder) =>
		holder == ini.Preamble ? null : holder == ini.Epilogue ? ini.Sections.LastOrDefault() : ini.Sections.First(s => s.Body == holder);

	public static void InsertAfter(IniDocument ini, IniSection? previous, IniSection section) =>
		ini.Sections.Insert(previous is null ? 0 : ini.Sections.IndexOf(previous) + 1, section);

	public static IEnumerable<NotedBlock> In(List<IniNode> holder, string note)
	{
		var starts = Enumerable.Range(0, holder.Count).Where(i => IsNote(holder[i], note)).ToList();

		foreach (var (at, start) in starts.Index())
		{
			var limit = at + 1 < starts.Count ? starts[at + 1] : holder.Count;
			var nodes = holder[start..End(holder, start, limit)];

			if (Parse(nodes) is { } section)
				yield return new NotedBlock(section, nodes);
		}
	}

	private static int End(List<IniNode> holder, int start, int limit)
	{
		var comments = holder[start..limit].TakeWhile(n => n is IniComment).Select(Line).ToList();
		var next = comments.FindIndex(comments.FindIndex(IsHeader) + 1, IsHeader);
		if (next >= 0)
			return start + next;

		var end = start + comments.Count;

		return end + holder[end..limit].TakeWhile(n => n is IniBlank).Count();
	}

	private static bool IsNote(IniNode node, string note) =>
		node is IniComment comment && comment.Text.Trim() == note;

	private static IniSection? Parse(List<IniNode> nodes) =>
		IniDocument.Parse(string.Join('\n', nodes.Skip(1).Select(Line))).Sections.FirstOrDefault();

	private static string Line(IniNode node) => node is IniComment comment ? comment.Text.Trim() : "";

	private static bool IsHeader(string line) => line.StartsWith('[');
}
