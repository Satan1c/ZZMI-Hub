using System.Globalization;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Text;

public sealed partial class Language
{
	public const string EnglishId = "en";

	private readonly IReadOnlyDictionary<MessageCode, string> _templates;

	public Language(string id, string name, IReadOnlyDictionary<MessageCode, string> templates, IReadOnlyList<Message>? problems = null, string madeFor = "")
	{
		(Id, Name, _templates, Problems, MadeFor) = (id, name, templates, problems ?? [], madeFor);
	}

	public static readonly Language English = new(EnglishId, "English", LanguageReader.BuiltIn());

	public static Language Current { get; set; } = English;

	public string Id { get; }

	public string Name { get; }

	public IReadOnlyList<Message> Problems { get; }

	public string MadeFor { get; }

	public Message? Warning => Problems switch
	{
		[] => null,
		[{ Code: MessageCode.NotValid } failed] => failed,
		_ => Message.Of(MessageCode.LanguagePartlyUsed, Name, Problems.Count, MadeFor),
	};

	public string Template(MessageCode code) => _templates.TryGetValue(code, out var template) ? template : English._templates[code];

	public string Format(Message message)
	{
		var text = string.Format(PluralFormat.Instance, Template(message.Code), [.. message.Args]);
		return message.Cause is { } cause ? $"{text}: {Format(cause)}" : text;
	}

	public string Sentence(Message message)
	{
		var text = Format(message);
		var opensWithValue = Template(message.Code).StartsWith('{');
		return $"{(opensWithValue ? text : char.ToUpperInvariant(text[0]) + text[1..])}{(text.EndsWith('.') ? "" : ".")}";
	}

	public static int Values(string template) =>
		PlaceholderRegex().Matches(template).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) + 1).DefaultIfEmpty(0).Max();

	public static bool IsCount(string template, int value) =>
		PluralRegex().Matches(template).Any(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) == value);

	[GeneratedRegex(@"\{(\d+)")]
	private static partial Regex PlaceholderRegex();

	[GeneratedRegex(@"\{(\d+):[^{}|]*\|")]
	private static partial Regex PluralRegex();
}
