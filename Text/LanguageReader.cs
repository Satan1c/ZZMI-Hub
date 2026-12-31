using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Text;

public static class LanguageReader
{
	public const string MessagesFile = "messages.csv";

	private static readonly Dictionary<string, MessageCode> Codes =
		Enum.GetValues<MessageCode>().ToDictionary(c => c.ToString(), StringComparer.Ordinal);

	public static string BuiltInText()
	{
		using var stream = typeof(LanguageReader).Assembly.GetManifestResourceStream($"{Language.EnglishId}/{MessagesFile}")!;
		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	internal static Dictionary<MessageCode, string> BuiltIn() =>
		Csv.Read(BuiltInText()).Skip(1).ToDictionary(row => Codes[row.Fields[0]], row => row.Fields[1]);

	public static (Dictionary<MessageCode, string> Templates, List<Message> Problems) Read(string file, string text)
	{
		var templates = new Dictionary<MessageCode, string>();
		var problems = new List<Message>();
		var rows = Csv.Read(text);
		if (rows.Count == 0)
			return (templates, problems);

		var header = rows[0].Fields.Select(f => f.Trim().ToLowerInvariant()).ToList();
		var (key, value) = (header.IndexOf("key"), header.IndexOf("text"));
		if (key < 0 || value < 0)
			return (templates, [Message.Of(MessageCode.LanguageLineMalformed, file, rows[0].Line)]);

		foreach (var row in rows.Skip(1))
		{
			if (Problem(file, row, key, value, templates) is { } problem)
				problems.Add(problem);
		}

		return (templates, problems);
	}

	private static Message? Problem(string file, CsvRow row, int key, int value, Dictionary<MessageCode, string> templates)
	{
		if (!row.Closed || row.Fields.Count <= Math.Max(key, value))
			return Message.Of(MessageCode.LanguageLineMalformed, file, row.Line);

		var (name, text) = (row.Fields[key].Trim(), row.Fields[value]);
		if (text.Length == 0)
			return null;
		if (!Codes.TryGetValue(name, out var code))
			return Message.Of(MessageCode.LanguageKeyUnknown, file, row.Line, name);
		if (!Fits(text, Language.English.Template(code)))
			return Message.Of(MessageCode.LanguageTextMismatch, file, row.Line, name);

		return templates.TryAdd(code, text) ? null : Message.Of(MessageCode.LanguageKeyRepeated, file, row.Line, name);
	}

	private static bool Fits(string text, string english)
	{
		try
		{
			_ = string.Format(PluralFormat.Instance, text, [.. Samples(english)]);
			return true;
		}
		catch (FormatException)
		{
			return false;
		}
	}

	private static IEnumerable<object?> Samples(string english) =>
		Enumerable.Range(0, Language.Values(english)).Select(value => Language.IsCount(english, value) ? "1" : "");
}
