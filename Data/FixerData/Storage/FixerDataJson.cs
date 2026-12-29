using System.Text.Json.Serialization;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Storage;

[JsonSourceGenerationOptions(
	PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
	DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
	RespectNullableAnnotations = true,
	WriteIndented = true,
	IndentCharacter = '\t',
	IndentSize = 1,
	NewLine = "\n")]
[JsonSerializable(typeof(FixerDatabase))]
[JsonSerializable(typeof(List<ComponentSnapshot>))]
internal sealed partial class FixerDataJson : JsonSerializerContext;
