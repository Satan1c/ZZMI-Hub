using System.Text.Json;
using System.Text.Json.Serialization;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Storage;

internal sealed class DhashConverter : JsonConverter<ulong>
{
	public override ulong Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		var text = reader.GetString();

		return DhashText.TryParse(text, out var dhash) ? dhash : throw new JsonException($"'{text}' is not a dhash.");
	}

	public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options) =>
		writer.WriteStringValue(DhashText.Of(value));
}
