namespace ZZMI_Hub.Gui.ViewModels.Wording;

public static class Shorten
{
	public const string Mark = "…";

	public static string Of(string text, int maxChars)
	{
		var budget = Math.Max(maxChars, 1);
		if (text.Length <= budget)
			return text;

		if (budget <= Mark.Length)
			return Mark;

		var room = budget - Mark.Length;
		var at = HeadLength(text, room);

		var tail = room - at;
		return tail <= 1 ? Head(text, room) + Mark
			: Head(text, at) + Mark + Tail(text, tail);
	}

	private static int HeadLength(string text, int room)
	{
		var mid = room / 2;
		var at = -1;
		var best = int.MaxValue;
		for (var i = 1; i < text.Length && i < room; i++)
		{
			if (text[i] is not ('\\' or '.' or '/'))
				continue;
			var diff = Math.Abs(i - mid);
			if (diff < best)
			{
				at = i + 1;
				best = diff;
			}
		}

		return at < 1 ? mid : at;
	}

	private static string Head(string text, int length) =>
		length > 0 && char.IsSurrogatePair(text, length - 1) ? text[..(length - 1)] : text[..length];

	private static string Tail(string text, int length)
	{
		var start = text.Length - length;
		return char.IsSurrogatePair(text, start - 1) ? text[(start + 1)..] : text[start..];
	}
}
