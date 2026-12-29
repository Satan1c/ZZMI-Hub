using System.Globalization;

namespace ZZMI_Hub.Gui.ViewModels.Analysis.Variables;

public static class ValueRanges
{
	private const int ShortestRun = 3;

	public static IReadOnlyList<string> Compact(IReadOnlyList<string> values)
	{
		var result = new List<string>();
		var at = 0;
		while (at < values.Count)
		{
			var last = RunEnd(values, at);
			if (last - at + 1 >= ShortestRun)
			{
				result.Add($"{values[at]}-{values[last]}");
				at = last + 1;
			}
			else
			{
				result.Add(values[at]);
				at++;
			}
		}

		return result;
	}

	private static int RunEnd(IReadOnlyList<string> values, int start)
	{
		if (!TryWhole(values[start], out var previous))
			return start;

		var last = start;
		while (last + 1 < values.Count && previous < long.MaxValue && TryWhole(values[last + 1], out var next) && next == previous + 1)
		{
			previous = next;
			last++;
		}

		return last;
	}

	private static bool TryWhole(string text, out long number) =>
		long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number)
		&& number.ToString(CultureInfo.InvariantCulture) == text;
}
