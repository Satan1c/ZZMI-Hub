using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Json;

internal static class JsonTextEdit
{
	private const string Unit = "\t";
	private static readonly JsonReaderOptions Lenient = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
	private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	private sealed record Property(int Start, int ValueStart, int ValueEnd, JsonTokenType Kind, int LastItemEnd, bool HasItem);

	private readonly record struct Found(int ObjectStart, int FirstProperty, Property? Target);

	public static JsonNode? Get(string? json, string name)
	{
		if (string.IsNullOrWhiteSpace(json))
			return null;

		try
		{
			return (JsonNode.Parse(json, documentOptions: JsonMerge.Lenient) as JsonObject)?[name];
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static string SetProperty(string? json, string name, JsonNode value)
	{
		var text = Text(json);
		var found = Scan(text, name, null);
		var eol = text.Contains("\r\n") ? "\r\n" : "\n";

		return found.Target is { } target
			? text[..target.ValueStart] + Render(value, LineIndent(text, target.Start), eol) + text[target.ValueEnd..]
			: Insert(text, found, name, value, eol);
	}

	public static string AddToArray(string? json, string name, string item)
	{
		var text = Text(json);
		var found = Scan(text, name, item);
		if (found.Target is not { } target)
			return SetProperty(text, name, new JsonArray(JsonValue.Create(item)));

		if (target.Kind != JsonTokenType.StartArray)
			throw new MessageException(MessageCode.LspJsonNotArray, name);

		if (target.HasItem)
			return text;

		var quoted = Quote(item);

		return target.LastItemEnd < 0
			? text.Insert(target.ValueStart + 1, quoted)
			: text.Insert(target.LastItemEnd, ", " + quoted);
	}

	private static string Text(string? json) => string.IsNullOrWhiteSpace(json) ? "{}\n" : json;

	private static string Insert(string text, Found found, string name, JsonNode value, string eol)
	{
		if (found.FirstProperty < 0)
			return text.Insert(found.ObjectStart + 1, eol + Unit + Quote(name) + ": " + Render(value, Unit, eol) + eol);

		var indent = LineIndent(text, found.FirstProperty);

		return indent is null
			? text.Insert(found.FirstProperty, Quote(name) + ": " + Render(value, null, eol) + ", ")
			: text.Insert(found.FirstProperty, Quote(name) + ": " + Render(value, indent, eol) + "," + eol + indent);
	}

	private static string? LineIndent(string text, int position)
	{
		var prefix = text[(text.LastIndexOf('\n', position) + 1)..position];

		return prefix.Length > 0 && prefix.All(character => character is ' ' or '\t') ? prefix : null;
	}

	private static string Render(JsonNode node, string? indent, string eol)
	{
		if (indent is null || node is not JsonObject members)
			return node.ToJsonString(Compact);

		var lines = members.Select(member => indent + indent + Quote(member.Key) + ": " + Render(member.Value!, indent + indent, eol));

		return "{" + eol + string.Join("," + eol, lines) + eol + indent + "}";
	}

	private static string Quote(string text) => JsonValue.Create(text).ToJsonString(Compact);

	private static Found Scan(string text, string name, string? item)
	{
		try
		{
			return Walk(Encoding.UTF8.GetBytes(text), name, item);
		}
		catch (JsonException exception)
		{
			throw new MessageException(MessageCode.LspJsonInvalid, exception.Message);
		}
	}

	private static Found Walk(byte[] bytes, string name, string? item)
	{
		var reader = new Utf8JsonReader(bytes, Lenient);
		reader.Read();
		if (reader.TokenType != JsonTokenType.StartObject)
			throw new MessageException(MessageCode.LspJsonNotObject);

		var objectStart = Chars(bytes, reader.TokenStartIndex);
		var first = -1;
		Property? target = null;
		reader.Read();

		while (reader.TokenType == JsonTokenType.PropertyName)
		{
			var start = Chars(bytes, reader.TokenStartIndex);
			var wanted = reader.ValueTextEquals(name);
			first = first < 0 ? start : first;
			reader.Read();

			if (wanted)
				target = ReadValue(ref reader, bytes, start, item);
			else
				reader.Skip();

			reader.Read();
		}

		reader.Read();

		return new Found(objectStart, first, target);
	}

	private static Property ReadValue(ref Utf8JsonReader reader, byte[] bytes, int start, string? item)
	{
		var valueStart = Chars(bytes, reader.TokenStartIndex);
		var kind = reader.TokenType;
		if (kind == JsonTokenType.StartArray && item is not null)
			return ReadItems(ref reader, bytes, start, valueStart, item);

		reader.Skip();

		return new Property(start, valueStart, Chars(bytes, reader.BytesConsumed), kind, -1, false);
	}

	private static Property ReadItems(ref Utf8JsonReader reader, byte[] bytes, int start, int valueStart, string item)
	{
		var lastItemEnd = -1;
		var hasItem = false;
		reader.Read();

		while (reader.TokenType != JsonTokenType.EndArray)
		{
			hasItem |= reader.TokenType == JsonTokenType.String && reader.ValueTextEquals(item);
			reader.Skip();
			lastItemEnd = Chars(bytes, reader.BytesConsumed);
			reader.Read();
		}

		return new Property(start, valueStart, Chars(bytes, reader.BytesConsumed), JsonTokenType.StartArray, lastItemEnd, hasItem);
	}

	private static int Chars(byte[] bytes, long length) => Encoding.UTF8.GetCharCount(bytes, 0, (int)length);
}
