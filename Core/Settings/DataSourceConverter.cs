using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZZMI_Hub.Core.Settings;

public sealed class DataSourceConverter : JsonConverter<DataSource>
{
	public override DataSource Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		var name = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
		reader.Skip();

		var known = Enum.TryParse<DataSource>(name, ignoreCase: true, out var source) && Enum.IsDefined(source);
		return known ? source : DataSource.Release;
	}

	public override void Write(Utf8JsonWriter writer, DataSource value, JsonSerializerOptions options) =>
		writer.WriteStringValue(value.ToString());
}
