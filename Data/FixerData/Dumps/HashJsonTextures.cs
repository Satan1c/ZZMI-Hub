using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZZMI_Hub.Data.FixerData.Dumps;

internal sealed class HashJsonTextures
{
	[JsonPropertyName("component_name")] public string ComponentName { get; set; } = "";

	[JsonPropertyName("textures")] public Dictionary<string, JsonElement>? Textures { get; set; }
}

internal sealed class HashJsonTexture
{
	[JsonPropertyName("dhash")] public string? Dhash { get; set; }
	[JsonPropertyName("format")] public string? Format { get; set; }
}
