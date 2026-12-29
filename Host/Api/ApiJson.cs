using System.Text.Json.Serialization;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Host.Api;

[JsonSourceGenerationOptions(
	PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
	DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
	UseStringEnumConverter = true)]
[JsonSerializable(typeof(ApiCatalog))]
[JsonSerializable(typeof(ApiRunRequest))]
[JsonSerializable(typeof(ApiRunReport))]
[JsonSerializable(typeof(ApiAnalyzeRequest))]
[JsonSerializable(typeof(ApiAnalysisReport))]
[JsonSerializable(typeof(ApiModsRequest))]
[JsonSerializable(typeof(ApiModList))]
[JsonSerializable(typeof(ApiMessage))]
[JsonSerializable(typeof(string))]
public sealed partial class ApiJson : JsonSerializerContext;
