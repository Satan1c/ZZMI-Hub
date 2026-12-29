namespace ZZMI_Hub.Gui.ViewModels.Wording;

public static class LinesWord
{
	public static string Of(IReadOnlyList<int> lines)
	{
		if (lines.Count == 0)
			return "";
		if (lines.Count == 1)
			return $"line {lines[0]}";

		var parts = new List<string>();
		var start = lines[0];
		var last = lines[0];
		foreach (var line in lines.Skip(1))
		{
			if (line == last + 1)
			{
				last = line;
				continue;
			}

			parts.Add(Run(start, last));
			start = last = line;
		}

		parts.Add(Run(start, last));
		return $"lines {string.Join(", ", parts)}";
	}

	private static string Run(int start, int last) => start == last ? $"{start}" : $"{start}-{last}";
}
