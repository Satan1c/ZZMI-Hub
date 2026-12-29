using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Mods.Analysis;

public enum DrawKind
{
	Indexed,
	IndexedAuto,
	Vertices,
}

public sealed partial record DrawCall(ScopedEntry Entry, DrawKind Kind, int Count, int Start, int BaseVertex, string? ObjectName, int? AnnotatedVertices)
{
	[GeneratedRegex(@"^\s*(?<name>.+?)\s*\((?<count>[0-9]{1,9})\)\s*$")]
	private static partial Regex AnnotationRegex();

	public static DrawCall? From(ScopedEntry entry)
	{
		var key = entry.Entry.Key;
		var kind = key.Equals("drawindexed", StringComparison.OrdinalIgnoreCase) ? DrawKind.Indexed
			: key.Equals("draw", StringComparison.OrdinalIgnoreCase) ? DrawKind.Vertices
			: (DrawKind?)null;
		if (kind is null)
			return null;

		var value = entry.Entry.ValueCode;
		if (value.Equals("auto", StringComparison.OrdinalIgnoreCase))
			return new DrawCall(entry, DrawKind.IndexedAuto, 0, 0, 0, null, null);

		var numbers = value.Split(',').Select(p => int.TryParse(p.Trim(), out var n) ? n : (int?)null).ToArray();
		if (numbers.Length < 2 || numbers[0] is null || numbers[1] is null)
			return null;

		var (name, vertices) = Annotation(entry);
		return new DrawCall(entry, kind.Value, numbers[0]!.Value, numbers[1]!.Value, numbers.ElementAtOrDefault(2) ?? 0, name, vertices);
	}

	private static (string? Name, int? Vertices) Annotation(ScopedEntry entry)
	{
		var position = entry.Container.IndexOf(entry.Entry);
		if (position <= 0 || entry.Container[position - 1] is not IniComment comment)
			return (null, null);

		var match = AnnotationRegex().Match(comment.Text);
		return match.Success ? (match.Groups["name"].Value, int.Parse(match.Groups["count"].Value)) : (comment.Text.Trim(), null);
	}
}
