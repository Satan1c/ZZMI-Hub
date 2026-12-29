namespace ZZMI_Hub.Gui.ViewModels.Wording;

public sealed record TextSpan(string Text, bool IsCode);

public static class MessageSpans
{
	public static IReadOnlyList<TextSpan> Of(string text)
	{
		if (OddTicks(text))
		{
			var last = text.LastIndexOf('`');
			var spans = Parse(text[..last]).ToList();
			spans.Add(new TextSpan(text[last..], false));
			return [.. spans];
		}

		return Parse(text);
	}

	public static string Plain(string text) => string.Concat(Of(text).Select(s => s.Text));

	private static bool OddTicks(string text)
	{
		var odd = false;
		foreach (var c in text)
			if (c == '`')
				odd = !odd;
		return odd;
	}

	private static IReadOnlyList<TextSpan> Parse(string text)
	{
		List<TextSpan> spans = [];
		var code = false;
		var start = 0;
		for (var i = 0; i <= text.Length; i++)
		{
			if (i < text.Length && text[i] != '`')
				continue;

			if (i > start)
				spans.Add(new TextSpan(text[start..i], code));
			start = i + 1;
			if (i < text.Length)
				code = !code;
		}

		return [.. spans];
	}
}
