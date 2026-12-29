using System.Text.Json.Serialization;

namespace ZZMI_Hub.Text;

public sealed class LanguageManifest
{
	public const string FileName = "manifest.json";

	public string Name { get; set; } = "";

	public string Version { get; set; } = "1.0.0";

	public string Author { get; set; } = "";

	public string App { get; set; } = "";

	public string? Git { get; set; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true, RespectNullableAnnotations = true)]
[JsonSerializable(typeof(LanguageManifest))]
internal sealed partial class LanguageJson : JsonSerializerContext;
