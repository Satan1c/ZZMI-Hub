using System.Buffers;
using System.Globalization;

namespace ZZMI_Hub.Core.Buffers.Dumps;

internal static class DumpLines
{
	private static readonly SearchValues<char> DigitsAndSpace = SearchValues.Create("0123456789 ");

	public static IEnumerable<string> Of(string text)
	{
		var start = 0;
		while (true)
		{
			var end = text.IndexOf('\n', start);
			if (end < 0)
			{
				yield return text[start..];
				yield break;
			}

			yield return text[start..end];
			start = end + 1;
		}
	}

	public static bool IsIndexTriangle(ReadOnlySpan<char> line) =>
		!line.IsEmpty && char.IsAsciiDigit(line[0]) && !line.ContainsAnyExcept(DigitsAndSpace);

	public static void AddIndices(List<uint> indices, ReadOnlySpan<char> triangle)
	{
		foreach (var range in triangle.Split(' '))
		{
			var token = triangle[range];
			if (!token.IsEmpty)
				indices.Add(uint.Parse(token));
		}
	}

	public static double[] ParseNumbers(ReadOnlySpan<char> text)
	{
		var numbers = new double[text.Count(',') + 1];
		var next = 0;
		foreach (var range in text.Split(','))
			numbers[next++] = double.Parse(text[range], NumberStyles.Float, CultureInfo.InvariantCulture);

		return numbers;
	}
}
