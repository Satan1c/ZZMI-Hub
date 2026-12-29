namespace ZZMI_Hub.Core.Buffers.Dumps;

internal static class VertexLine
{
	public static bool TryParse(
		ReadOnlySpan<char> line,
		out ReadOnlySpan<char> vertexIndex,
		out ReadOnlySpan<char> name,
		out ReadOnlySpan<char> semanticIndex,
		out ReadOnlySpan<char> values)
	{
		name = semanticIndex = values = default;
		var at = 0;
		if (!SkipPrefix(line, ref at, out vertexIndex) || !SkipSemantic(line, ref at, out name, out semanticIndex))
			return false;

		if (!line[at..].StartsWith(": ", StringComparison.Ordinal))
			return false;

		values = line[(at + 2)..];
		return true;
	}

	private static bool SkipPrefix(ReadOnlySpan<char> line, scoped ref int at, out ReadOnlySpan<char> vertexIndex)
	{
		vertexIndex = default;
		if (!line.StartsWith("vb", StringComparison.Ordinal))
			return false;

		at = 2;
		if (!SkipDigits(line, ref at, out _) || !Skip(line, ref at, '['))
			return false;

		var indexStart = at;
		if (!SkipDigits(line, ref at, out var indexLength) || !Skip(line, ref at, ']') || !Skip(line, ref at, '+'))
			return false;

		vertexIndex = line.Slice(indexStart, indexLength);
		return SkipDigits(line, ref at, out _) && Skip(line, ref at, ' ');
	}

	private static bool SkipSemantic(
		ReadOnlySpan<char> line, scoped ref int at, out ReadOnlySpan<char> name, out ReadOnlySpan<char> semanticIndex)
	{
		name = semanticIndex = default;
		var nameStart = at;
		while (at < line.Length && char.IsAsciiLetterUpper(line[at]))
			at++;

		if (at == nameStart)
			return false;

		name = line[nameStart..at];
		SkipDigits(line, ref at, out var indexLength);
		semanticIndex = line.Slice(at - indexLength, indexLength);
		return true;
	}

	private static bool SkipDigits(ReadOnlySpan<char> line, ref int at, out int count)
	{
		count = 0;
		while (at + count < line.Length && char.IsAsciiDigit(line[at + count]))
			count++;

		at += count;
		return count > 0;
	}

	private static bool Skip(ReadOnlySpan<char> line, ref int at, char expected)
	{
		if (at >= line.Length || line[at] != expected)
			return false;

		at++;
		return true;
	}
}
