using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZZMI_Hub.Data.FixerData.Storage;

internal sealed class VersionDateConverter : JsonConverter<DateOnly>
{
	private const string Format = "yyyy-MM-dd";

	public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		var text = reader.GetString();

		return TryParseDay(text, out var day) ? day : throw new JsonException($"'{text}' is not a date.");
	}

	public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options) =>
		writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));

	private static bool TryParseDay(string? text, out DateOnly day)
	{
		day = default;
		if (text is null)
			return false;

		var isTimestamp = text.Length > Format.Length && text[Format.Length] == 'T'
			&& DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _);

		return DateOnly.TryParseExact(isTimestamp ? text[..Format.Length] : text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
	}
}
