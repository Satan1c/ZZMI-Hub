using System.Buffers;

namespace ZZMI_Hub.Core.Lsp.Json;

internal static class TomlTable
{
	private static readonly SearchValues<char> BareKeyCharacters =
		SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-");

	public static IReadOnlyList<string>? Body(string? text, string section, string name)
	{
		var lines = Lines(text);
		if (Find(lines, section, name) is not { } range)
			return null;

		return [.. lines.Skip(range.Start + 1).Take(range.End - range.Start - 1).Select(line => line.Trim()).Where(line => line.Length > 0 && line[0] != '#')];
	}

	public static string Set(string? text, string section, string name, IReadOnlyList<string> body)
	{
		var lines = Lines(text);
		List<string> table = [Header(section, name), .. body];

		if (Find(lines, section, name) is { } range)
		{
			lines.RemoveRange(range.Start, range.End - range.Start);
			lines.InsertRange(range.Start, table);
		}
		else
			Append(lines, table);

		return string.Join(Eol(text), lines);
	}

	public static string Remove(string? text, string section, string name)
	{
		var lines = Lines(text);
		if (Find(lines, section, name) is { } range)
			lines.RemoveRange(range.Start, range.End - range.Start);

		return string.Join(Eol(text), lines);
	}

	private static void Append(List<string> lines, List<string> table)
	{
		if (lines.Count > 0 && lines[^1].Length == 0)
			lines.RemoveAt(lines.Count - 1);

		if (lines.Count > 0 && lines[^1].Trim().Length > 0)
			lines.Add("");

		lines.AddRange(table);
		lines.Add("");
	}

	private static (int Start, int End)? Find(List<string> lines, string section, string name)
	{
		var headers = Headers(section, name);
		var start = lines.FindIndex(line => IsHeader(line, headers));
		if (start < 0)
			return null;

		var end = lines.FindIndex(start + 1, line => line.TrimStart().StartsWith('['));
		end = end < 0 ? lines.Count : end;
		while (end - 1 > start && lines[end - 1].Trim() is "" or ['#', ..])
			end--;

		return (start, end);
	}

	private static bool IsHeader(string line, string[] headers)
	{
		var text = line.Trim();

		return headers.Any(header => text.StartsWith(header, StringComparison.Ordinal) && text[header.Length..].TrimStart() is "" or ['#', ..]);
	}

	private static string Header(string section, string name) => $"[{section}.{Key(name)}]";

	private static string[] Headers(string section, string name) => [Header(section, name), $"[{section}.\"{name}\"]"];

	private static string Key(string name) => name.AsSpan().ContainsAnyExcept(BareKeyCharacters) ? $"\"{name}\"" : name;

	private static string Eol(string? text) => text?.Contains("\r\n") == true ? "\r\n" : "\n";

	private static List<string> Lines(string? text) => string.IsNullOrEmpty(text) ? [] : [.. text.Split(Eol(text))];
}
